namespace Compze.Threading.Tests.Infrastructure.SystemBX;

///<summary>Contains extensions on <see cref="string"/></summary>
static class StringBX
{
   /// <summary>
   /// Each line of the string indented by <paramref name="depth"/> times <paramref name="indent"/>, its lines ending in <see cref="Environment.NewLine"/>.<br/>
   /// A line ends at any line ending, whichever the string has.
   /// </summary>
   static string IndentToDepth(this string it, string indent, int depth) => string.Join(Environment.NewLine, it.ReplaceLineEndings().Split(Environment.NewLine).Select(line => string.Join(string.Empty, Enumerable.Repeat(indent, depth)) + line));
   static string IndentSpaces(this string it, int count = 3) => it.IndentToDepth(" ", count);
   internal static string Indent(this string it) => it.IndentSpaces();

   internal static string Pluralize(this int count, string theString) => count == 1 ? theString : $"{theString}s";
}
