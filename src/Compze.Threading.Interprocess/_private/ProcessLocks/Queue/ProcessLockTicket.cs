using Compze.Contracts;
using System.Runtime.Versioning;

namespace Compze.Threading.Interprocess._private.ProcessLocks.Queue;

///<summary>A waiter's place in line is one locked byte beyond the end of the lock file. The lowest locked byte goes first.<br/>
/// Closing the handle gives up the place, even when the operating system closes it because the process died.</summary>
///<remarks>The numbers are offsets on the file itself so every path to it shares one queue. They never touch its contents<br/>
/// or the separate byte a Windows holder locks. Only assigning a number needs <see cref="IssuingTickets"/>. Once assigned,<br/>
/// earlier tickets can only disappear, so a single probe of the whole range before us tells us when we are first.</remarks>
sealed class ProcessLockTicket : IDisposable
{
   const long IssuingTickets = 1L << 60;
   const long First = IssuingTickets + 1;
   const long End = First + (1L << 48);

   readonly TicketFile _file;
   readonly long _number;

   ProcessLockTicket(TicketFile file, long number)
   {
      _file = file;
      _number = number;
   }

   internal bool IsFirst => _number == First || _file.IsFree(First, _number);

   public void Dispose() => _file.Dispose();

   ///<summary>Null while another waiter is taking a number or something keeps us from opening the file.</summary>
   internal static ProcessLockTicket? TryJoin(string path)
   {
      var file = TicketFile.TryOpen(path);
      if(file == null) return null;
      try
      {
         if(!file.TryLock(IssuingTickets, 1)) return null;
         var number = NextNumber(file);
         Invariant.Assert(file.TryLock(number, 1));
         file.Unlock(IssuingTickets, 1);
         var ticket = new ProcessLockTicket(file, number);
         file = null;
         return ticket;
      }
      finally
      {
         file?.Dispose();
      }
   }

   ///<summary>Called under the family's exclusive guard, which keeps new waiters from opening the file until deletion ends.</summary>
   [SupportedOSPlatform("linux")]
   internal static bool HasWaitersOnLinux(string path)
   {
      using var file = new LinuxTicketFile(path);
      return !file.IsFree(First, End);
   }

   ///<summary>Find the first suffix free of tickets. A hole left by a departing waiter is usable only if nobody waits<br/>
   /// above it. A departure during the search can leave an extra gap, but never puts us ahead of a live ticket.<br/>
   /// One probe for an empty queue, at most 48 more however many tickets have come and gone.</summary>
   static long NextNumber(TicketFile file)
   {
      if(file.IsFree(First, End)) return First;

      var occupied = First;
      var free = End;
      while(free - occupied > 1)
      {
         var middle = occupied + (free - occupied) / 2;
         if(file.IsFree(middle, free)) free = middle;
         else occupied = middle;
      }

      State.Assert(free < End, () => "The process lock has run out of ticket numbers.");
      return free;
   }
}
