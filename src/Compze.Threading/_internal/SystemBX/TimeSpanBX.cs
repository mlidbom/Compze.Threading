namespace Compze.Threading._internal.SystemBX;

static class TimeSpanBX
{
   extension(TimeSpan)
   {
      public static TimeSpan Min(TimeSpan first, TimeSpan second) => first < second ? first : second;
   }
}
