using System.Globalization;

namespace Compze.Threading.Tests.Infrastructure.SystemBX;

/// <summary>A collection of extensions to work with timespans</summary>
public static class TimeSpanBX
{
   static readonly TimeSpan OneMicrosecond = 1.Microseconds();
   static readonly TimeSpan OneMillisecond = 1.Milliseconds();
   static readonly TimeSpan OneMinute = TimeSpan.FromMinutes(1);

   const long TicksPerMillisecond = TimeSpan.TicksPerMillisecond; //10000
   const long TicksPerMicroSecond = TicksPerMillisecond / 1000;   //10
   const double MicrosecondsPerTick = 1.0 / TicksPerMicroSecond;  //0.1

   const double TicksPerNanosecond = TicksPerMicroSecond / 1000.0; //0.01
   const double NanosecondsPerTick = 1.0 / TicksPerNanosecond;     //100.0

   static TimeSpan Ticks(this long ticks) => TimeSpan.FromTicks(ticks);

   static double TotalNanoseconds(this TimeSpan @this) => @this.Ticks * NanosecondsPerTick;

   static double TotalMicroseconds(this TimeSpan self) => self.Ticks * MicrosecondsPerTick;

   static TimeSpan Microseconds(this int microseconds) => (microseconds * TicksPerMicroSecond).Ticks();

   /// <summary>Returns a TimeSpan <paramref name="this"/> milliseconds long.</summary>
   public static TimeSpan Milliseconds(this int @this) => TimeSpan.FromMilliseconds(@this);

   /// <summary>Returns a TimeSpan <paramref name="this"/> milliseconds long.</summary>
   public static TimeSpan Milliseconds(this long @this) => TimeSpan.FromMilliseconds(@this);

   /// <summary>Returns a TimeSpan <paramref name="this"/> milliseconds long.</summary>
   public static TimeSpan Milliseconds(this double @this) => TimeSpan.FromMilliseconds(@this);

   /// <summary>Returns a TimeSpan <paramref name="this"/> seconds long.</summary>
   public static TimeSpan Seconds(this int @this) => TimeSpan.FromSeconds(@this);

   /// <summary>Returns a TimeSpan <paramref name="this"/> seconds long.</summary>
   public static TimeSpan Seconds(this long @this) => TimeSpan.FromSeconds(@this);

   /// <summary>Returns a TimeSpan <paramref name="this"/> seconds long.</summary>
   public static TimeSpan Seconds(this double @this) => TimeSpan.FromSeconds(@this);

   internal static TimeSpan MultiplyBy(this TimeSpan @this, double times) => TimeSpan.FromTicks((long)(@this.Ticks * times));

   static string ToStringInvariant(this TimeSpan @this, string format) => @this.ToString(format, CultureInfo.InvariantCulture);

   internal static string FormatReadable(this TimeSpan? time) => time == null ? "" : time.Value.FormatReadable();

   /// <summary>
   /// Formats <paramref name="time"/> for a person to read, to the tick, with the fraction of a second in groups of three digits:<br/>
   /// a time of a minute or more as <c>[d.]hh:mm:ss.fff_fff_f</c>, the layout of .NET's constant format for a <see cref="TimeSpan"/>,<br/>
   /// a time of a millisecond or more as <c>ss.fff_fff_f</c>,<br/>
   /// and a shorter time in microseconds, or in nanoseconds when it is under a microsecond.
   /// </summary>
   internal static string FormatReadable(this TimeSpan time)
   {
      if(time >= OneMillisecond)
         return $"{time.ToStringInvariant(WholeSecondsFormat())}.{FractionOfASecondInGroupsOfThreeDigits()}";

      return time >= OneMicrosecond
                ? $"{time.TotalMicroseconds().ToString(CultureInfo.InvariantCulture)} microseconds"
                : $"{time.TotalNanoseconds().ToString(CultureInfo.InvariantCulture)} nanoseconds";

      string WholeSecondsFormat() => time.Days > 0 ? @"d\.hh\:mm\:ss"
                                     : time >= OneMinute ? @"hh\:mm\:ss"
                                     : "ss";

      string FractionOfASecondInGroupsOfThreeDigits()
      {
         var sevenDigitFraction = time.ToStringInvariant("fffffff");
         return $"{sevenDigitFraction[..3]}_{sevenDigitFraction[3..6]}_{sevenDigitFraction[6..]}";
      }
   }

   ///<summary>Returns the smallest timespans</summary>
   internal static TimeSpan Min(this IEnumerable<TimeSpan> @this) => @this.Min(currentTimeSpan => currentTimeSpan.TotalMilliseconds).Milliseconds();

   ///<summary>Returns the largest timespans</summary>
   internal static TimeSpan Max(this IEnumerable<TimeSpan> @this) => @this.Max(currentTimeSpan => currentTimeSpan.TotalMilliseconds).Milliseconds();

   ///<summary>Returns the sum of the timespans</summary>
   internal static TimeSpan Sum(this IEnumerable<TimeSpan> @this) => @this.Sum(currentTimeSpan => currentTimeSpan.TotalMilliseconds).Milliseconds();

   ///<summary>Returns the average of the timespans</summary>
   internal static TimeSpan Average(this IEnumerable<TimeSpan> @this) => @this.Average(currentTimeSpan => currentTimeSpan.TotalMilliseconds).Milliseconds();
}
