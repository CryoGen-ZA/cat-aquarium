using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

/// <summary>
/// Writes the API chapter into a Word document: an index of types, then every type under its namespace. The document
/// supplies the styles. Everything between the paragraphs holding its two bookmarks is replaced, as bookmarks survive
/// saving in both Word and LibreOffice.
/// </summary>
internal sealed class ApiChapter
{
    private const string StartBookmark = "generated_api_start";
    private const string EndBookmark = "generated_api_end";
    private const string BookmarkPrefix = "api_";
    private const string LinkIdPrefix = "apiSource";

    // Word refuses longer names.
    private const int MaxBookmarkLength = 40;

    // Far above the ids Word gives the bookmarks in the rest of the document.
    private const int FirstBookmarkId = 1000000;

    private readonly MainDocumentPart _part;
    private readonly Paragraph _start;
    private readonly Paragraph _end;
    private readonly Dictionary<string, string> _bookmarks = new Dictionary<string, string>();
    private readonly Dictionary<string, List<ApiType>> _typesByName = new Dictionary<string, List<ApiType>>();
    private int _nextBookmarkId = FirstBookmarkId;
    private int _nextLinkId;

    private ApiChapter(MainDocumentPart part, Paragraph start, Paragraph end)
    {
        _part = part;
        _start = start;
        _end = end;
    }

    /// <summary>Replaces the chapter in the document.</summary>
    /// <returns>Links elsewhere in the document to types that no longer exist.</returns>
    public static List<string> Write(string path, IReadOnlyCollection<ApiType> types)
    {
        if (!File.Exists(path)) throw new IOException($"{path} not found. Run from the repository root.");

        RefuseIfOpen(path);

        // Edited in memory, so that a failure part way leaves the document whole.
        using var memory = new MemoryStream();
        memory.Write(File.ReadAllBytes(path));
        List<string> deadLinks;
        using (WordprocessingDocument document = WordprocessingDocument.Open(memory, true))
        {
            MainDocumentPart part = document.MainDocumentPart;
            Paragraph start = Marker(part, StartBookmark);
            Paragraph end = Marker(part, EndBookmark);
            if (start == null || end == null || !start.IsBefore(end))
            {
                throw new InvalidDataException($"{path} has lost the bookmark \"{StartBookmark}\" or \"{EndBookmark}\" " +
                                               "around the API chapter, so there is nowhere to write it.");
            }

            new ApiChapter(part, start, end).Fill(types);
            deadLinks = DeadLinks(part.Document);
        }

        string temporary = path + ".tmp";
        File.WriteAllBytes(temporary, memory.ToArray());
        File.Move(temporary, path, true);
        return deadLinks;
    }

    private static void RefuseIfOpen(string path)
    {
        string folder = Path.GetDirectoryName(path) ?? "";
        string name = Path.GetFileName(path);

        // The files Word and LibreOffice leave beside a document while it is open.
        string[] locks = { $"~${name.Substring(2)}", $".~lock.{name}#" };
        string found = locks.Select(file => Path.Combine(folder, file)).FirstOrDefault(File.Exists);
        if (found != null)
        {
            throw new IOException($"{path} is open. Close it first (or delete \"{found}\" if it is not).");
        }
    }

    private static Paragraph Marker(MainDocumentPart part, string bookmark)
    {
        return part.Document.Body.Elements<Paragraph>().FirstOrDefault(paragraph =>
            paragraph.Descendants<BookmarkStart>().Any(mark => mark.Name == bookmark));
    }

    private static List<string> DeadLinks(Document document)
    {
        var bookmarks = document.Descendants<BookmarkStart>().Select(mark => mark.Name?.Value).ToHashSet();
        return document.Descendants<Hyperlink>().Select(link => link.Anchor?.Value)
            .Where(anchor => anchor != null && anchor.StartsWith(BookmarkPrefix) && !bookmarks.Contains(anchor))
            .Distinct().ToList();
    }

    private void Fill(IReadOnlyCollection<ApiType> types)
    {
        while (_start.NextSibling() != _end)
        {
            _start.NextSibling().Remove();
        }

        RemoveUnusedSourceLinks();
        foreach (ApiType type in types)
        {
            _bookmarks.Add(Key(type), NewBookmark(type.Name));
            string name = WithoutGenerics(type.Name);
            if (!_typesByName.TryGetValue(name, out List<ApiType> named))
            {
                _typesByName.Add(name, named = new List<ApiType>());
            }

            named.Add(type);
        }

        var spaces = types.GroupBy(type => type.Namespace).OrderBy(group => group.Key, StringComparer.Ordinal).ToList();
        foreach (var space in spaces)
        {
            _bookmarks.Add(space.Key, NewBookmark($"ns_{space.Key}"));
        }

        Heading("Heading2", "Index of types", NewBookmark("index_of_types"));
        foreach (var space in spaces)
        {
            Append("APIIndexGroup", Link(_bookmarks[space.Key], space.Key, "Hyperlink"));
            foreach (ApiType type in space)
            {
                Paragraph entry = Append("APIIndex", Link(_bookmarks[Key(type)], type.Name, "CodeLink"));
                string summary = FirstSentence(type.Doc);
                if (summary.Length > 0) AddText(entry, $"  {summary}", type);
            }
        }

        foreach (var space in spaces)
        {
            Heading("Heading2", space.Key, _bookmarks[space.Key]);
            foreach (ApiType type in space)
            {
                AddType(type);
            }
        }
    }

    private void RemoveUnusedSourceLinks()
    {
        var used = _part.Document.Descendants<Hyperlink>().Select(link => link.Id?.Value).ToHashSet();
        foreach (HyperlinkRelationship link in _part.HyperlinkRelationships
                     .Where(link => link.Uri.OriginalString.StartsWith("../Assets/") && !used.Contains(link.Id)).ToList())
        {
            _part.DeleteReferenceRelationship(link);
        }
    }

    private void AddType(ApiType type)
    {
        Heading("APIType", type.Name, _bookmarks[Key(type)]);
        AddSignature(type.Signature, type.Name.Split('.').Last(), true);
        AddDoc(type.Doc, type);

        Paragraph source = Append("APISource", Text("Source: "));
        foreach (string file in type.Files)
        {
            if (file != type.Files.Min) source.AppendChild(Text(", "));
            source.AppendChild(FileLink(file));
        }

        foreach (var (title, members) in type.Sections())
        {
            Append("APISection", Text(title));
            foreach (ApiMember member in members)
            {
                AddSignature(member.Signature, member.Name, member.Doc.Length > 0);
                AddDoc(member.Doc, type);
            }
        }
    }

    /// Shows a declaration with its name in bold.
    private void AddSignature(string signature, string name, bool keepWithNext)
    {
        Paragraph paragraph = Append("APISignature");
        if (keepWithNext) paragraph.ParagraphProperties.KeepNext = new KeepNext();

        // The name is what comes before the parameters, not a type of the same name in front of it.
        int end = signature.IndexOf('(');
        if (end < 0) end = signature.Length;
        Match match = Regex.Matches(signature.Substring(0, end), $@"(?<!\w){Regex.Escape(name)}(?!\w)").LastOrDefault();
        if (match == null)
        {
            AddLines(paragraph, signature);
            return;
        }

        AddLines(paragraph, signature.Substring(0, match.Index));
        Run bold = Text(name);
        bold.RunProperties = new RunProperties(new Bold());
        paragraph.AppendChild(bold);
        AddLines(paragraph, signature.Substring(match.Index + name.Length));
    }

    private static void AddLines(Paragraph paragraph, string text)
    {
        string[] lines = text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            if (i > 0) paragraph.AppendChild(new Run(new Break()));
            if (lines[i].Length > 0) paragraph.AppendChild(Text(lines[i]));
        }
    }

    private void AddDoc(string doc, ApiType type)
    {
        foreach (string block in doc.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            if (!block.StartsWith("- "))
            {
                AddText(Append("APIText"), block, type);
                continue;
            }

            foreach (string note in block.Split('\n'))
            {
                AddText(Append("APINote"), note.Substring(2), type);
            }
        }
    }

    /// Adds text whose code is between backticks. Code that names a type links to it.
    private void AddText(Paragraph paragraph, string text, ApiType from)
    {
        string[] parts = text.Split('`');
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length == 0) continue;

            if (i % 2 == 0)
            {
                paragraph.AppendChild(Text(parts[i]));
                continue;
            }

            ApiType target = Find(parts[i], from);
            OpenXmlElement code = target == null || target == from
                ? Text(parts[i], "CodeText")
                : Link(_bookmarks[Key(target)], parts[i], "CodeLink");
            paragraph.AppendChild(code);
        }
    }

    /// The type a name in the code's comments refers to, whether alone or followed by a member.
    private ApiType Find(string name, ApiType from)
    {
        name = WithoutGenerics(name.Split('(')[0]);
        while (name.Length > 0)
        {
            if (_typesByName.TryGetValue(name, out List<ApiType> named))
            {
                return named.FirstOrDefault(type => type.Namespace == from.Namespace)
                       ?? (named.Count == 1 ? named[0] : null);
            }

            name = name.Substring(0, Math.Max(0, name.LastIndexOf('.')));
        }

        return null;
    }

    private void Heading(string style, string text, string bookmark)
    {
        string id = (_nextBookmarkId++).ToString();
        Append(style, new BookmarkStart { Id = id, Name = bookmark }, Text(text), new BookmarkEnd { Id = id });
    }

    private Paragraph Append(string style, params OpenXmlElement[] content)
    {
        var paragraph = new Paragraph(new ParagraphProperties(new ParagraphStyleId { Val = style }));
        paragraph.Append(content);
        _end.InsertBeforeSelf(paragraph);
        return paragraph;
    }

    private static Run Text(string text, string style = null)
    {
        var run = new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve });
        if (style != null) run.RunProperties = new RunProperties(new RunStyle { Val = style });
        return run;
    }

    private static Hyperlink Link(string bookmark, string text, string style)
    {
        return new Hyperlink(Text(text, style)) { Anchor = bookmark, History = true };
    }

    private Hyperlink FileLink(string file)
    {
        string id = $"{LinkIdPrefix}{_nextLinkId++}";
        _part.AddHyperlinkRelationship(new Uri($"../{file.Replace(" ", "%20")}", UriKind.Relative), true, id);
        return new Hyperlink(Text(Path.GetFileName(file), "Hyperlink")) { Id = id, History = true };
    }

    private string NewBookmark(string name)
    {
        string bookmark = BookmarkPrefix + Regex.Replace(name, @"\W", "_");
        bookmark = bookmark.Substring(0, Math.Min(bookmark.Length, MaxBookmarkLength));
        for (int i = 2; _bookmarks.ContainsValue(bookmark); i++)
        {
            string suffix = $"_{i}";
            int kept = Math.Min(bookmark.Length, MaxBookmarkLength - suffix.Length);
            bookmark = bookmark.Substring(0, kept) + suffix;
        }

        return bookmark;
    }

    private static string Key(ApiType type) => $"{type.Namespace}.{type.Name}";

    private static string WithoutGenerics(string name) => Regex.Replace(name, "<[^>]*>", "");

    private static string FirstSentence(string doc)
    {
        string first = doc.Split("\n\n")[0];
        if (first.StartsWith("- ")) return "";

        int end = first.IndexOf(". ", StringComparison.Ordinal);
        return end < 0 ? first : first.Substring(0, end + 1);
    }
}
