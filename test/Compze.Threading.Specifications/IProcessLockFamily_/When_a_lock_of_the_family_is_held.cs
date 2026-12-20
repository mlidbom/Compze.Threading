using Compze.Must;
using Compze.Threading.Interprocess;
using Compze.xUnitBDD;
using static Compze.Must.MustActions;

namespace Compze.Threading.Specifications.IProcessLockFamily_;

public class When_a_lock_of_the_family_is_held : ProcessLockFamilySpecification
{
   const string HoldersPurpose = "a specification that holds a lock of the family";

   readonly IProcessLockHold _hold;

   public When_a_lock_of_the_family_is_held() => _hold = Holding(Family.CreateLock(LockName).Take(HoldersPurpose, WaitTimeout.Zero))!;

   [XF] public void a_TryTake_with_a_WaitTimeout_of_zero_of_the_same_lock_name_of_another_family_over_the_folder_returns_null() =>
      Holding(AnotherInstanceOfTheFamily().CreateLock(LockName).TryTake(Purpose, WaitTimeout.Zero)).Must().BeNull();

   [XF] public void a_TryTake_with_a_WaitTimeout_of_zero_of_another_lock_name_returns_a_hold() =>
      Holding(Family.CreateLock("another lock name").TryTake(Purpose, WaitTimeout.Zero)).Must().NotBeNull();

   [XF] public void a_TryTake_with_a_WaitTimeout_of_zero_of_the_lock_name_in_capitals_returns_a_hold() =>
      Holding(Family.CreateLock(LockName.ToUpperInvariant()).TryTake(Purpose, WaitTimeout.Zero)).Must().NotBeNull();

   [XF] public void a_Take_that_gives_up_names_the_lock_name() =>
      Invoking(() => Holding(Family.CreateLock(LockName).Take(Purpose, WaitTimeout.Milliseconds(100)))).Must().Throw<TimeoutException>()
                                                                                                      .Which.Message.Must().Contain(LockName);

   [XF] public void a_Take_that_gives_up_says_what_the_holder_holds_it_for() =>
      Invoking(() => Holding(Family.CreateLock(LockName).Take(Purpose, WaitTimeout.Milliseconds(100)))).Must().Throw<TimeoutException>()
                                                                                                      .Which.Message.Must().Contain(HoldersPurpose);

   [XF] public void FindLastHolderDescription_says_what_the_holder_holds_it_for() =>
      AnotherInstanceOfTheFamily().CreateLock(LockName).FindLastHolderDescription().Must().Contain(HoldersPurpose);

   public class and_the_hold_is_disposed : When_a_lock_of_the_family_is_held
   {
      public and_the_hold_is_disposed() => _hold.Dispose();

      [XF] public void a_TryTake_with_a_WaitTimeout_of_zero_of_the_lock_name_returns_a_hold() =>
         Holding(AnotherInstanceOfTheFamily().CreateLock(LockName).TryTake(Purpose, WaitTimeout.Zero)).Must().NotBeNull();

      [XF] public void the_folder_keeps_only_the_familys_guard() => FilesInTheFamilysFolder().Must().SequenceEqual(["family.guard"]);

      [XF] public void FindLastHolderDescription_returns_null() => Family.CreateLock(LockName).FindLastHolderDescription().Must().BeNull();

      public class and_disposed_again_after_another_holder_has_taken_the_lock : and_the_hold_is_disposed
      {
         public and_disposed_again_after_another_holder_has_taken_the_lock()
         {
            Holding(AnotherInstanceOfTheFamily().CreateLock(LockName).Take(Purpose, WaitTimeout.Zero));
            _hold.Dispose();
         }

         [XF] public void the_other_holder_still_holds_the_lock() => Holding(Family.CreateLock(LockName).TryTake(Purpose, WaitTimeout.Zero)).Must().BeNull();
      }
   }
}
