// Rewrites the scripting API chapter of the Technical Document from the source of the game's scripts, leaving the rest
// of the document as it is. Close the document, then run from the repository root:
//   dotnet run --project Tools/ApiDocs
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

const string SourceRoot = "Assets/CatQuarium/Scripts";
const string DocumentPath = "docs/Cat-Quarium Technical Document.docx";
string[] rpcNames = { "ServerRpc", "ObserversRpc", "TargetRpc" };

if (!Directory.Exists(SourceRoot))
{
    Console.Error.WriteLine($"{SourceRoot} not found. Run from the repository root.");
    return 1;
}

var options = new CSharpParseOptions(LanguageVersion.Latest, DocumentationMode.Parse,
    preprocessorSymbols: new[] { "UNITY_EDITOR", "DEVELOPMENT_BUILD" });
var types = new SortedDictionary<string, ApiType>(StringComparer.Ordinal);
var files = Directory.GetFiles(SourceRoot, "*.cs", SearchOption.AllDirectories)
    .Select(path => path.Replace('\\', '/'))
    .Where(path => !path.Contains("/Tests/"))
    .OrderBy(path => path, StringComparer.Ordinal);
foreach (string path in files)
{
    SyntaxNode root = CSharpSyntaxTree.ParseText(File.ReadAllText(path), options).GetRoot();
    foreach (MemberDeclarationSyntax node in root.DescendantNodes().OfType<MemberDeclarationSyntax>())
    {
        if (node is BaseTypeDeclarationSyntax || node is DelegateDeclarationSyntax)
        {
            AddType(node, path);
        }
    }
}

try
{
    List<string> deadLinks = ApiChapter.Write(DocumentPath, types.Values);
    Console.WriteLine($"Wrote {types.Count} types to {DocumentPath}.");
    Console.WriteLine("If its length changed, click in the contents page and press F9 to refresh the page numbers.");
    foreach (string link in deadLinks)
    {
        Console.WriteLine($"Warning: the document links to a type that is gone: {link}");
    }

    return 0;
}
catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidDataException)
{
    Console.Error.WriteLine($"{e.Message} Nothing was changed.");
    return 1;
}

void AddType(MemberDeclarationSyntax node, string path)
{
    if (!IsVisible(node)) return;

    var outer = node.Ancestors().OfType<BaseTypeDeclarationSyntax>().Reverse().ToList();
    if (outer.Any(parent => !IsVisible(parent))) return;

    string space = string.Join(".", node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
        .Reverse().Select(n => n.Name.ToString()));
    if (space.Length == 0) space = "Global";

    string name = string.Join(".", outer.Cast<MemberDeclarationSyntax>().Append(node).Select(NameOf));
    string key = $"{space}.{name}";
    if (!types.TryGetValue(key, out ApiType type))
    {
        type = new ApiType { Namespace = space, Name = name, Signature = TypeSignature(node) };
        types.Add(key, type);
    }

    type.Files.Add(path);
    if (type.Doc.Length == 0) type.Doc = Doc(node);

    if (node is EnumDeclarationSyntax enumeration)
    {
        foreach (EnumMemberDeclarationSyntax value in enumeration.Members)
        {
            type.Add("Values", value.Identifier.Text, Clean(value.WithAttributeLists(default).ToString()), Doc(value));
        }
    }
    else if (node is TypeDeclarationSyntax declaration)
    {
        // A record's parameters are its properties.
        foreach (MemberDeclarationSyntax member in declaration.Members)
        {
            AddMember(type, member, declaration is InterfaceDeclarationSyntax);
        }
    }
}

void AddMember(ApiType type, MemberDeclarationSyntax member, bool inInterface)
{
    if (member is BaseTypeDeclarationSyntax || member is DelegateDeclarationSyntax) return;

    string rpc = member.AttributeLists.SelectMany(list => list.Attributes)
        .Select(attribute => attribute.Name.ToString())
        .FirstOrDefault(rpcNames.Contains);
    if (!inInterface && !IsVisible(member) && rpc == null) return;

    switch (member)
    {
        case ConstructorDeclarationSyntax constructor:
            type.Add("Constructors", constructor.Identifier.Text, Header(constructor.WithBody(null).WithExpressionBody(null)
                .WithInitializer(null).WithSemicolonToken(default)), Doc(member));
            break;
        case MethodDeclarationSyntax method:
            string signature = Header(method.WithBody(null).WithExpressionBody(null).WithSemicolonToken(default));
            if (rpc != null) signature = $"[{rpc}]\n{signature}";
            type.Add(rpc != null ? "Network calls" : "Methods", method.Identifier.Text, signature, Doc(member));
            break;
        case OperatorDeclarationSyntax op:
            type.Add("Operators", "operator",
                Header(op.WithBody(null).WithExpressionBody(null).WithSemicolonToken(default)), Doc(member));
            break;
        case PropertyDeclarationSyntax property:
            type.Add("Properties", property.Identifier.Text, $"{Header(property.WithAccessorList(null).WithExpressionBody(null)
                .WithInitializer(null).WithSemicolonToken(default))} {Accessors(property.AccessorList)}", Doc(member));
            break;
        case IndexerDeclarationSyntax indexer:
            type.Add("Properties", "this", $"{Header(indexer.WithAccessorList(null).WithExpressionBody(null)
                .WithSemicolonToken(default))} {Accessors(indexer.AccessorList)}", Doc(member));
            break;
        case EventFieldDeclarationSyntax events:
            type.Add("Events", events.Declaration.Variables[0].Identifier.Text, Header(events), Doc(member));
            break;
        case EventDeclarationSyntax custom:
            type.Add("Events", custom.Identifier.Text, Header(custom.WithAccessorList(null).WithSemicolonToken(default)), Doc(member));
            break;
        case FieldDeclarationSyntax field:
            bool constant = field.Modifiers.Any(SyntaxKind.ConstKeyword);
            FieldDeclarationSyntax shown = constant
                ? field
                : field.WithDeclaration(field.Declaration.WithVariables(SyntaxFactory.SeparatedList(
                    field.Declaration.Variables.Select(variable => variable.WithInitializer(null)))));
            type.Add("Fields", field.Declaration.Variables[0].Identifier.Text, Header(shown), Doc(member));
            break;
    }
}

static bool IsVisible(MemberDeclarationSyntax node)
{
    bool isPublic = node.Modifiers.Any(SyntaxKind.PublicKeyword);
    bool isProtected = node.Modifiers.Any(SyntaxKind.ProtectedKeyword)
                       && !node.Modifiers.Any(SyntaxKind.PrivateKeyword);
    return isPublic || isProtected;
}

static string NameOf(MemberDeclarationSyntax node)
{
    return node switch
    {
        TypeDeclarationSyntax type => type.Identifier.Text + type.TypeParameterList,
        BaseTypeDeclarationSyntax type => type.Identifier.Text,
        DelegateDeclarationSyntax type => type.Identifier.Text + type.TypeParameterList,
        _ => throw new InvalidOperationException(node.Kind().ToString())
    };
}

static string TypeSignature(MemberDeclarationSyntax node)
{
    return node switch
    {
        TypeDeclarationSyntax type => Header(type.WithMembers(default).WithOpenBraceToken(default)
            .WithCloseBraceToken(default).WithSemicolonToken(default)),
        EnumDeclarationSyntax type => Header(type.WithMembers(default).WithOpenBraceToken(default)
            .WithCloseBraceToken(default).WithSemicolonToken(default)),
        _ => Header(node)
    };
}

// The declaration without its attributes or comments, on as few lines as the source used.
static string Header(MemberDeclarationSyntax node)
{
    return Clean(node.WithAttributeLists(default).ToString());
}

static string Clean(string code)
{
    code = Regex.Replace(code, @"^\s*(//|#).*$", "", RegexOptions.Multiline);
    return Regex.Replace(code, @"\s+", " ").Trim().TrimEnd(';').Trim();
}

static string Accessors(AccessorListSyntax list)
{
    if (list == null) return "{ get; }";

    var shown = list.Accessors
        .Where(a => !a.Modifiers.Any(SyntaxKind.PrivateKeyword) && !a.Modifiers.Any(SyntaxKind.InternalKeyword))
        .Select(a => (a.Modifiers.Count > 0 ? $"{a.Modifiers} " : "") + a.Keyword.Text + ";");
    return $"{{ {string.Join(" ", shown)} }}";
}

static string Doc(SyntaxNode node)
{
    var comment = node.GetLeadingTrivia().Select(trivia => trivia.GetStructure())
        .OfType<DocumentationCommentTriviaSyntax>().LastOrDefault();
    if (comment == null) return "";

    var body = new StringBuilder();
    var notes = new StringBuilder();
    foreach (XmlNodeSyntax part in comment.Content)
    {
        if (part is XmlElementSyntax element)
        {
            string tag = element.StartTag.Name.ToString();
            string text = Flow(element.Content);
            string name = element.StartTag.Attributes.OfType<XmlNameAttributeSyntax>()
                .FirstOrDefault()?.Identifier.ToString();
            switch (tag)
            {
                case "summary":
                case "remarks": body.Append($" {text}\n\n"); break;
                case "param":
                case "typeparam": notes.Append($"- `{name}`: {text}\n"); break;
                case "returns": notes.Append($"- Returns: {text}\n"); break;
                default: body.Append($" {Inline(part)}"); break;
            }
        }
        else
        {
            body.Append(Inline(part));
        }
    }

    var paragraphs = body.ToString().Split("\n\n").Select(Squash).Where(p => p.Length > 0);
    string result = string.Join("\n\n", paragraphs);
    if (notes.Length > 0) result = $"{result}\n\n{notes.ToString().TrimEnd()}".Trim();
    return result;
}

static string Flow(SyntaxList<XmlNodeSyntax> content)
{
    return Squash(string.Concat(content.Select(Inline)));
}

static string Inline(XmlNodeSyntax node)
{
    switch (node)
    {
        case XmlTextSyntax text:
            return string.Concat(text.TextTokens
                .Select(token => token.IsKind(SyntaxKind.XmlTextLiteralNewLineToken) ? " " : token.ValueText));
        case XmlEmptyElementSyntax empty:
            XmlAttributeSyntax attribute = empty.Attributes.FirstOrDefault();
            return attribute switch
            {
                XmlCrefAttributeSyntax cref => $"`{cref.Cref.ToString().Replace('{', '<').Replace('}', '>')}`",
                XmlNameAttributeSyntax name => $"`{name.Identifier}`",
                XmlTextAttributeSyntax other => $"`{string.Concat(other.TextTokens.Select(t => t.ValueText))}`",
                _ => ""
            };
        case XmlElementSyntax element:
            return Flow(element.Content);
        default:
            return "";
    }
}

static string Squash(string text) => Regex.Replace(text, @"\s+", " ").Trim();

internal sealed class ApiMember
{
    public string Name;
    public string Signature;
    public string Doc;
}

internal sealed class ApiType
{
    private static readonly string[] Order =
        { "Values", "Fields", "Constructors", "Properties", "Events", "Methods", "Operators", "Network calls" };

    private readonly Dictionary<string, List<ApiMember>> _members = new Dictionary<string, List<ApiMember>>();

    public string Namespace;
    public string Name;
    public string Signature;
    public string Doc = "";
    public readonly SortedSet<string> Files = new SortedSet<string>(StringComparer.Ordinal);

    public void Add(string section, string name, string signature, string doc)
    {
        if (!_members.TryGetValue(section, out List<ApiMember> list))
        {
            list = new List<ApiMember>();
            _members.Add(section, list);
        }

        list.Add(new ApiMember { Name = name, Signature = signature, Doc = doc });
    }

    public IEnumerable<(string, List<ApiMember>)> Sections()
    {
        return Order.Where(_members.ContainsKey).Select(section => (section, _members[section]));
    }
}
