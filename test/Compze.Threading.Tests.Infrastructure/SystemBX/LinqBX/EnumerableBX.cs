using Compze.Internals.Contracts;
using Compze.Underscore;
using JetBrains.Annotations;
using static Compze.Internals.Contracts.Contract;

// ReSharper disable PossibleMultipleEnumeration

namespace Compze.Threading.Tests.Infrastructure.SystemBX.LinqBX;

/// <summary/>
public static class EnumerableBX
{
   /// <summary>Executes <paramref name="action"/> for each element in the sequence <paramref name="source"/> and returns the original sequence.</summary>
   public static IEnumerable<TSource> ForEach<TSource, TReturn>(this IEnumerable<TSource> source, [InstantHandle] Func<TSource, TReturn> action) =>
      Argument.NotNull2(source, action)
              .__(() => source._tap(it =>
               {
                  foreach(var item in it)
                  {
                     action(item);
                  }
               }));

   /// <summary>Executes <paramref name="action"/> for each element in the sequence <paramref name="source"/> and returns the original sequence.</summary>
   public static IEnumerable<T> ForEach<T>(this IEnumerable<T> source, [InstantHandle] Action<T> action) =>
      Argument.NotNull2(source, action)
              .__(() => source._tap(it =>
               {
                  foreach(var item in it)
                  {
                     action(item);
                  }
               }));

   /// <summary>Executes <paramref name="action"/> for each element in the sequence <paramref name="source"/> and returns the original sequence.</summary>
   public static IEnumerable<T> ForEach<T>(this IEnumerable<T> source, [InstantHandle] Action<T, int> action) =>
      Argument.NotNull2(source, action)
              .__(() => source._tap(it =>
               {
                  var index = 0;
                  foreach(var item in it)
                  {
                     action(item, index++);
                  }
               }));

   /// <summary>
   /// generates a sequence of integers beginning with <paramref name="me"/> where each element is
   /// the previous element plus one that includes the upper bound <paramref name="guard"/>
   /// </summary>
   public static IEnumerable<int> Through(this int me, int guard)
   {
      while(me <= guard)
      {
         yield return me++;
      }
   }
}
