namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>
/// The names PCRE2 10.45 takes after <c>\p</c> for properties .NET has no tables for, found by trying each with rg 16.0.0. They tell a
/// property that snip search lacks from one that does not exist.
/// </summary>
internal static class Pcre2PropertyNames
{
    private static readonly HashSet<string> Scripts = Split(
        """
        adlam adlm aghb ahom anatolianhieroglyphs arab arabic armenian armi armn avestan avst bali balinese bamu bamum bass bassavah
        batak batk beng bengali bhaiksuki bhks bopo bopomofo brah brahmi brai braille bugi buginese buhd buhid cakm canadianaboriginal
        cans cari carian caucasianalbanian chakma cham cher cherokee chorasmian chrs common copt coptic cpmn cprt cuneiform cypriot
        cyprominoan cyrillic cyrl deseret deva devanagari diak divesakuru dogr dogra dsrt dupl duployan egyp egyptianhieroglyphs elba
        elbasan elym elymaic ethi ethiopic gara garay geor georgian glag glagolitic gong gonm goth gothic gran grantha greek grek
        gujarati gujr gukh gunjalagondi gurmukhi guru gurungkhema han hang hangul hani hanifirohingya hano hanunoo hatr hatran hebr
        hebrew hira hiragana hluw hmng hmnp hung imperialaramaic inherited inscriptionalpahlavi inscriptionalparthian ital java javanese
        kaithi kali kana kannada katakana kawi kayahli khar kharoshthi khitansmallscript khmer khmr khoj khojki khudawadi kiratrai kits
        knda krai kthi lana lao laoo latin latn lepc lepcha limb limbu lina linb lineara linearb lisu lyci lycian lydi lydian mahajani
        mahj maka makasar malayalam mand mandaic mani manichaean marc marchen masaramgondi medefaidrin medf meeteimayek mend mendekikakui
        merc mero meroiticcursive meroitichieroglyphs miao mlym modi mong mongolian mro mroo mtei mult multani myanmar mymr nabataean
        nagm nagmundari nand nandinagari narb nbat newa newtailue nko nkoo nshu nushu nyiakengpuachuehmong ogam ogham olchiki olck
        oldhungarian olditalic oldnortharabian oldpermic oldpersian oldsogdian oldsoutharabian oldturkic olduyghur olonal onao oriya orkh
        orya osage osge osma osmanya ougr pahawhhmong palm palmyrene pauc paucinhau perm phag phagspa phli phlp phnx phoenician plrd prti
        psalterpahlavi qaac qaai rejang rjng rohg runic runr samaritan samr sarb saur saurashtra sgnw sharada shavian shaw shrd sidd
        siddham signwriting sind sinh sinhala sogd sogdian sogo sora sorasompeng soyo soyombo sund sundanese sunu sunuwar sylo
        sylotinagri syrc syriac tagalog tagb tagbanwa taile taitham taiviet takr takri tale talu tamil taml tang tangsa tangut tavt telu
        telugu tfng tglg thaa thaana thai tibetan tibt tifinagh tirh tirhuta tnsa todhri todr toto tulutigalari tutg ugar ugaritic
        unknown vai vaii vith vithkuqi wancho wara warangciti wcho xpeo xsux yezi yezidi yi yiii zanabazarsquare zanb zinh zyyy zzzz
        """);

    private static readonly HashSet<string> Others = Split(
        """
        alpha alphabetic bidic bidicontrol bidim bidimirrored cased caseignorable changeswhencasefolded changeswhencasemapped
        changeswhenlowercased changeswhentitlecased changeswhenuppercased ci cwcf cwcm cwl cwt cwu dash defaultignorablecodepoint dep
        deprecated di dia diacritic ebase ecomp emod emoji emojicomponent emojimodifier emojimodifierbase emojipresentation epres ext
        extendedpictographic extender extpict graphemebase graphemeextend graphemelink grbase grext grlink idc idcompatmathcontinue
        idcompatmathstart idcontinue ideo ideographic ids idsb idsbinaryoperator idst idstart idstrinaryoperator idsu idsunaryoperator
        incb joinc joincontrol loe logicalorderexception lower lowercase math mcm modifiercombiningmark nchar noncharactercodepoint
        patsyn patternsyntax patternwhitespace patws pcm prependedconcatenationmark qmark quotationmark radical regionalindicator ri sd
        sentenceterminal softdotted space sterm term terminalpunctuation uideo unifiedideograph upper uppercase variationselector vs
        whitespace wspace xidc xidcontinue xids xidstart
        """);

    private static readonly HashSet<string> BidirectionalClasses = Split("al an b bn control cs en es et fsi l lre lri lro m nsm on pdf pdi r rle rli rlo s ws");

    // What can stand before a colon or an equals sign.
    private static readonly Dictionary<string, HashSet<string>> ByPrefix = new(StringComparer.Ordinal)
    {
        ["sc"] = Scripts,
        ["script"] = Scripts,
        ["scx"] = Scripts,
        ["scriptextensions"] = Scripts,
        ["bc"] = BidirectionalClasses,
        ["bidiclass"] = BidirectionalClasses,
    };

    /// <summary>Whether PCRE2 knows a name.</summary>
    /// <param name="name">The name in lowercase, without spaces, hyphens and underscores.</param>
    public static bool Contains(string name)
    {
        int separator = name.AsSpan().IndexOfAny(':', '=');
        return separator < 0
            ? Scripts.Contains(name) || Others.Contains(name)
            : ByPrefix.TryGetValue(name[..separator], out HashSet<string>? values) && values.Contains(name[(separator + 1)..]);
    }

    private static HashSet<string> Split(string names) =>
        new(names.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
}
