using Snip.Csvkit.Agate.Types.ParseDateTime.Constants;

namespace Snip.Csvkit.Agate.Types.ParseDateTimeNlp;

/// <summary>
/// One tuple parsedatetime 2.6's <c>Calendar.nlp</c> returns (<c>__init__.py</c> lines 1956-1959):
/// <c>(parsed_datetime, flags, start_pos, end_pos, matched_text)</c>.
/// </summary>
/// <param name="Value">The naive <c>datetime.datetime(*parsed_datetime[:6])</c> of the parse.</param>
/// <param name="Context">The <c>pdtContext</c> the parse returned, <c>VERSION_CONTEXT_STYLE</c>'s flags.</param>
/// <param name="Start">Where the matched text starts, in code points.</param>
/// <param name="End">Where the matched text ends, in code points.</param>
/// <param name="MatchedText">The matched text, cut from the text as it was given.</param>
public sealed record ParseDateTimeNlpMatch(
    DateTime Value, ParseDateTimeContext Context, int Start, int End, string MatchedText);
