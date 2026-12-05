using Compze.Contracts;
using Compze.Threading.Testing._private;
using Compze.Threading.Tasks;
using Compze.Threading.Exceptions;
using System.Runtime.CompilerServices;

namespace Compze.Threading.Testing;

public partial interface IThreadGate
{
   private class Implementation : IThreadGate
   {
      public WaitTimeout WaitTimeout { get; }

      public bool IsOpen { get; private set; }

      public int Queued => _monitor.Read(() => _queuedThreads.Count);
      public int Passed => _monitor.Read(() => _passedThreads.Count);
      public int Requested => Volatile.Read(ref _requested);

      public IReadOnlyList<ThreadSnapshot> PassedThrough => _monitor.Read(() => _passedThreads.ToList());

      public IThreadGate Open() => _monitor.Update(() =>
      {
         IsOpen = true;
         _singlePass = null;
      }).__(this);

      public IThreadGate Close() => _monitor.Update(() =>
      {
         IsOpen = false;
      }).__(this);

      public IThreadGate SetPostPassThroughAction(Action<ThreadSnapshot> action) => _monitor.Update(() =>
      {
         _postPassThroughAction = action;
      }).__(this);

      public ThreadSnapshot AwaitLetOneThreadPassThrough(CancellationToken cancellationToken = default)
      {
         var pass = _monitor.Update(OpenForOnePass, cancellationToken);
         try
         {
            return _monitor.ReadWhen(() => _passedThreads.Count > pass.Index, () => _passedThreads[pass.Index], cancellationToken);
         }
         finally
         {
            WithdrawIfStillOpen(pass);
         }
      }

      public async Task<ThreadSnapshot> AwaitLetOneThreadPassThroughAsync(CancellationToken cancellationToken = default)
      {
         var pass = _monitor.Update(OpenForOnePass, cancellationToken);
         try
         {
            return await _monitor.ReadWhenAsync(() => _passedThreads.Count > pass.Index, () => _passedThreads[pass.Index], cancellationToken).caf();
         }
         finally
         {
            WithdrawIfStillOpen(pass);
         }
      }

      public bool TryAwait(Func<IThreadGate, bool> condition, WaitTimeout? timeout, CancellationToken cancellationToken, [CallerArgumentExpression(nameof(condition))] string? conditionExpression = null!) =>
         _monitor.Read(() => _monitor.TryAwait(() => condition(this), cancellationToken, waitTimeout: timeout), cancellationToken);

      public Task<bool> TryAwaitAsync(Func<IThreadGate, bool> condition, WaitTimeout? timeout, CancellationToken cancellationToken, [CallerArgumentExpression(nameof(condition))] string? conditionExpression = null!) =>
         _monitor.TryAwaitAsync(() => condition(this), cancellationToken, waitTimeout: timeout);

      public TResult ExecuteWithExclusiveLockWhen<TResult>(Func<IThreadGate, bool> condition, Func<TResult> func, CancellationToken cancellationToken = default, WaitTimeout? timeout = null, [CallerArgumentExpression(nameof(condition))] string? conditionExpression = null!)
         => _monitor.Update(() =>
         {
            try
            {
               using(_monitor.TakeUpdateLockWhen(() => condition(this), cancellationToken, waitTimeout: timeout))
               {
                  return func();
               }
            }
            catch(AwaitingConditionTimeoutException parentException)
            {
               throw TimedOutAwaiting(conditionExpression, parentException);
            }
         }, cancellationToken);

      public async Task<TResult> ExecuteWithExclusiveLockWhenAsync<TResult>(Func<IThreadGate, bool> condition, Func<TResult> func, CancellationToken cancellationToken = default, WaitTimeout? timeout = null, [CallerArgumentExpression(nameof(condition))] string? conditionExpression = null!)
      {
         try
         {
            return await _monitor.UpdateWhenAsync(() => condition(this), func, cancellationToken, waitTimeout: timeout).caf();
         }
         catch(AwaitingConditionTimeoutException parentException)
         {
            throw TimedOutAwaiting(conditionExpression, parentException);
         }
      }

      public Unit AwaitPassThrough(CancellationToken cancellationToken)
      {
         using var gate = BeginVisit(cancellationToken);
         var passingThread = new ThreadSnapshot();
         _monitor.Update(() => _queuedThreads.AddLast(passingThread));
         try
         {
            using(_monitor.TakeUpdateLockWhen(() => IsOpen, cancellationToken)) PassThrough(passingThread);
         }
         catch
         {
            _queuedThreads.Remove(passingThread);
            throw;
         }
         return unit;
      }

      public async Task AwaitPassThroughAsync(CancellationToken cancellationToken)
      {
         //Taken before the first await, so it records the caller's state, such as its ambient transaction.
         var passingThread = new ThreadSnapshot();
         using(BeginVisit(cancellationToken)) _queuedThreads.AddLast(passingThread);
         try
         {
            await _monitor.UpdateWhenAsync(() => IsOpen, () => PassThrough(passingThread), cancellationToken).caf();
         }
         catch
         {
            _monitor.Update(() => _queuedThreads.Remove(passingThread));
            throw;
         }
      }

      ///<summary>Opens the gate for exactly one pass: the passing thread closes it again. The pass records how many threads had passed before, the index in<br/>
      /// <see cref="_passedThreads"/> the one let through will have. Called holding the lock.</summary>
      SinglePass OpenForOnePass()
      {
         State.Assert(!IsOpen);
         IsOpen = true;
         return _singlePass = new SinglePass(_passedThreads.Count);
      }

      void WithdrawIfStillOpen(SinglePass pass) => _monitor.Update(() =>
      {
         if(_singlePass != pass) return;
         IsOpen = false;
         _singlePass = null;
      });

      ///<summary>Counts every request, including a visitor cancelled while waiting to register at the gate. When the lock is acquired,<br/>
      /// the visitor joins the queue before any other caller can observe the gate.</summary>
      IUpdateLock BeginVisit(CancellationToken cancellationToken)
      {
         try { return _monitor.TakeUpdateLock(cancellationToken); }
         finally { Interlocked.Increment(ref _requested); }
      }

      ///<summary>Lets <paramref name="passingThread"/>, queued at the open gate, pass through it, closing the gate behind it if it was opened for one pass,<br/>
      /// and runs the post-pass-through action. Called holding the update lock, with the gate open.</summary>
      void PassThrough(ThreadSnapshot passingThread)
      {
         if(_singlePass != null)
         {
            _singlePass = null;
            IsOpen = false;
         }

         _queuedThreads.Remove(passingThread);
         _passedThreads.Add(passingThread);
         _postPassThroughAction.Invoke(passingThread);
      }

      AwaitingConditionTimeoutException TimedOutAwaiting(string? conditionExpression, AwaitingConditionTimeoutException parentException) =>
         new(parentException,
             $"""

              Condition: '{conditionExpression}'
              Current state of gate:
              {this}
              Thread pool: {ThreadPoolCE.DescribeState()}
              """);

      internal Implementation(WaitTimeout waitTimeout, string? name = null) : this(waitTimeout, IAwaitableMonitor.New(LockTimeout.Default, waitTimeout), name) {}

      internal Implementation(WaitTimeout waitTimeout, IAwaitableMonitor sharedMonitor, string? name = null)
      {
         Name = name ?? Guid.NewGuid().ToString();
         _monitor = sharedMonitor;
         WaitTimeout = waitTimeout;
      }

      public override string ToString() => $"{{ {nameof(Name)}: {Name} {nameof(IsOpen)} : {IsOpen}, {nameof(Queued)}: {Queued}, {nameof(Passed)}: {Passed}, {nameof(Requested)}: {Requested} }}";

      string Name { get; }
      readonly IAwaitableMonitor _monitor;
      sealed class SinglePass(int index) { internal int Index { get; } = index; }
      SinglePass? _singlePass;
      Action<ThreadSnapshot> _postPassThroughAction = _ => {};
      int _requested;
      readonly LinkedList<ThreadSnapshot> _queuedThreads = [];
      readonly List<ThreadSnapshot> _passedThreads = [];
   }
}
