using Compze.Must;
using Compze.Utilities.Tests.Infrastructure;
using Compze.xUnitBDD;
using Xunit;
using static Compze.Must.MustActions;

namespace Compze.Threading.Testing.Specifications.Async;

[Collection(nameof(NonParallelCollection))]
public class TestingTaskRunner_ : UniversalTestBase
{
   readonly TestingTaskRunner _runner = TestingTaskRunner.WithTimeout(TimeSpan.FromSeconds(10));

   public class running_an_action : TestingTaskRunner_
   {
      bool _ranOnAThreadPoolThread = true;

      public running_an_action() => _runner.Start(() => { _ranOnAThreadPoolThread = Thread.CurrentThread.IsThreadPoolThread; });

      protected override async Task InitializeAsyncInternal()
      {
         await base.InitializeAsyncInternal();
         await _runner.DisposeAsync();
      }

      [XF] public void runs_it_on_a_thread_outside_the_thread_pool() => _ranOnAThreadPoolThread.Must().BeFalse();
   }

   public class running_an_async_function : TestingTaskRunner_
   {
      bool _ranToItsEnd;

      public running_an_async_function() => _runner.Start(async () =>
      {
         await Task.Yield();
         _ranToItsEnd = true;
      });

      protected override async Task InitializeAsyncInternal()
      {
         await base.InitializeAsyncInternal();
         await _runner.DisposeAsync();
      }

      [XF] public void disposal_awaits_it_to_its_end() => _ranToItsEnd.Must().BeTrue();
   }

   public class running_an_async_function_that_throws_after_awaiting : TestingTaskRunner_
   {
      public running_an_async_function_that_throws_after_awaiting() => _runner.Start(async () =>
      {
         await Task.Yield();
         throw new IntentionalSpecificationException();
      });

      [XF] public async Task disposal_fails_with_the_exception_it_threw() =>
         await InvokingAsync(async () => await _runner.DisposeAsync()).Must().ThrowAsync<IntentionalSpecificationException>();
   }

   public class running_two_actors_that_both_throw_the_second_once_the_first_has_thrown : TestingTaskRunner_
   {
      const string TheFirstActorsMessage = "Thrown on purpose by the first actor";
      const string TheSecondActorsMessage = "Thrown on purpose by the second actor";

      public running_two_actors_that_both_throw_the_second_once_the_first_has_thrown()
      {
         var first = _runner.RunAsync(() => throw new InvalidOperationException(TheFirstActorsMessage));
         _runner.Start(async () =>
         {
            await Task.WhenAny(first);
            throw new InvalidOperationException(TheSecondActorsMessage);
         });
      }

      [XF] public void disposal_fails_with_an_AggregateException_of_both_exceptions_in_the_order_they_were_thrown() =>
         Invoking(() => _runner.Dispose()).Must().Throw<AggregateException>()
                                          .Which.InnerExceptions.Select(it => it.Message).Must().SequenceEqual([TheFirstActorsMessage, TheSecondActorsMessage]);

      [XF] public async Task asynchronous_disposal_fails_with_an_AggregateException_of_both_exceptions_in_the_order_they_were_thrown() =>
         (await InvokingAsync(async () => await _runner.DisposeAsync()).Must().ThrowAsync<AggregateException>())
        .Which.InnerExceptions.Select(it => it.Message).Must().SequenceEqual([TheFirstActorsMessage, TheSecondActorsMessage]);
   }
}
