using System;
using System.Collections.Generic;
using System.IO;

namespace Notepad11
{
    /// <summary>Language definition: which Lexilla lexer, keywords and style→token mapping to use.</summary>
    public sealed class LanguageDef
    {
        public string Id;
        public string Name;
        public string[] Extensions;
        public string LexerName;
        public string[] KeywordSets;
        public string[] Properties;
        public bool CanFold;
        public int[] StyleMap;

        private TokenKind[] kinds;
        private static readonly int[] None = new int[0];

        public TokenKind StyleKind(int style)
        {
            if (kinds == null)
            {
                kinds = new TokenKind[128];
                for (int i = 0; i < kinds.Length; i++) kinds[i] = TokenKind.Default;
                if (StyleMap != null)
                {
                    for (int i = 0; i < StyleMap.Length && i < kinds.Length; i++)
                    {
                        int k = StyleMap[i];
                        if (k > 0 && k < (int)TokenKind.Count) kinds[i] = (TokenKind)k;
                    }
                }
            }
            if (style < 0 || style >= kinds.Length) return TokenKind.Default;
            return kinds[style];
        }
    }

    public static class Languages
    {
        public static readonly List<LanguageDef> All = new List<LanguageDef>();
        public static readonly LanguageDef PlainText;

        // token kind helpers for readable style maps
        private const int D = 0, C = 1, K = 2, S = 3, N = 4, F = 5, T = 6, V = 7, O = 10, P = 11, G = 12, A = 13, E = 14, H = 15, M = 16, B = 17, L = 18, X = 19, I = 20, R = 21, c = 9;

        static Languages()
        {
            PlainText = Add("text", "Plain Text", new string[] { ".txt", ".text", ".log", ".nfo", ".me" }, null, null, null, false, null);

            // ---------------- Python
            Add("python", "Python", new string[] { ".py", ".pyw", ".pyi", ".pyx" }, "python",
                new string[] {
                    "False None True and as assert async await break class continue def del elif else except finally for from global if import in is lambda nonlocal not or pass raise return try while with yield match case self cls print"
                },
                new string[] { "fold=1", "fold.compact=0", "fold.comment=1", "fold.quotes.python=1" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ N, /*3*/ S, /*4*/ S, /*5*/ K, /*6*/ S, /*7*/ S, /*8*/ T, /*9*/ F, /*10*/ O, /*11*/ V,
                    /*12*/ C, /*13*/ S, /*14*/ S, /*15*/ S, /*16*/ S
                });

            // ---------------- C / C++
            Add("cpp", "C / C++", new string[] { ".c", ".h", ".cpp", ".cc", ".cxx", ".hpp", ".hh", ".hxx", ".ino" }, "cpp",
                new string[] {
                    "alignas alignof asm auto bool break case catch char char8_t char16_t char32_t class concept const consteval constexpr constinit const_cast continue co_await co_return co_yield decltype default delete do double dynamic_cast else enum explicit export extern false float for friend goto if inline int long mutable namespace new noexcept nullptr operator private protected public register reinterpret_cast requires return short signed sizeof static static_assert static_cast struct switch template this thread_local throw true try typedef typeid typename union unsigned using virtual void volatile wchar_t while __attribute__ __declspec restrict _Bool _Complex",
                    "NULL size_t ssize_t ptrdiff_t int8_t int16_t int32_t int64_t uint8_t uint16_t uint32_t uint64_t intptr_t uintptr_t wchar_t char16_t char32_t FILE va_list std string vector map set list deque array pair tuple unique_ptr shared_ptr weak_ptr cout cin cerr endl nullptr_t",
                    "override final noexcept explicit virtual"
                },
                new string[] { "fold=1", "fold.comment=1", "fold.preprocessor=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ C, /*3*/ C, /*4*/ C, /*5*/ C, /*6*/ C, /*7*/ N, /*8*/ V, /*9*/ S, /*10*/ S, /*11*/ N,
                    /*12*/ P, /*13*/ O, /*14*/ V, /*15*/ S, /*16*/ S, /*17*/ S, /*18*/ C, /*19*/ C, /*20*/ C, /*21*/ C, /*22*/ S, /*23*/ C,
                    /*24*/ C, /*25*/ S, /*26*/ E, /*27*/ S
                });

            // ---------------- C#
            Add("csharp", "C#", new string[] { ".cs", ".csx" }, "cpp",
                new string[] {
                    "abstract as base bool break byte case catch char checked class const continue decimal default delegate do double else enum event explicit extern false finally fixed float for foreach goto if implicit in int interface internal is lock long namespace new null object operator out override params private protected public readonly ref return sbyte sealed short sizeof stackalloc static string struct switch this throw true try typeof uint ulong unchecked unsafe ushort using virtual void volatile while async await var dynamic yield nameof when where get set init record with global partial required file",
                    "Console Math String Object Int32 Int64 Double Boolean Char Decimal DateTime TimeSpan Guid Exception List Dictionary HashSet IEnumerable IList ICollection Array Task Thread Random StringBuilder Stream File Directory Path Encoding Environment Convert Tuple KeyValuePair Nullable Action Func",
                    "public private protected internal static readonly const virtual override abstract sealed async partial"
                },
                new string[] { "fold=1", "fold.comment=1", "fold.preprocessor=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ C, /*3*/ C, /*4*/ C, /*5*/ C, /*6*/ C, /*7*/ N, /*8*/ K, /*9*/ S, /*10*/ S, /*11*/ N,
                    /*12*/ P, /*13*/ O, /*14*/ T, /*15*/ S, /*16*/ S, /*17*/ S, /*18*/ C, /*19*/ C, /*20*/ C, /*21*/ C, /*22*/ S, /*23*/ C,
                    /*24*/ C, /*25*/ S, /*26*/ E, /*27*/ S
                });

            // ---------------- Java
            Add("java", "Java", new string[] { ".java" }, "cpp",
                new string[] {
                    "abstract assert boolean break byte case catch char class const continue default do double else enum extends final finally float for goto if implements import instanceof int interface long native new package private protected public return short static strictfp super switch synchronized this throw throws transient try void volatile while var record sealed permits yield true false null",
                    "String Object Integer Long Double Float Boolean Character Byte Short Math System List ArrayList Map HashMap Set HashSet Exception RuntimeException Thread Runnable StringBuilder Iterator Collection Collections Arrays Optional Stream"
                },
                new string[] { "fold=1", "fold.comment=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ C, /*3*/ C, /*4*/ C, /*5*/ C, /*6*/ C, /*7*/ N, /*8*/ K, /*9*/ S, /*10*/ S, /*11*/ N,
                    /*12*/ P, /*13*/ O, /*14*/ T, /*15*/ S, /*16*/ S, /*17*/ S, /*18*/ C, /*19*/ C, /*20*/ C, /*21*/ C, /*22*/ S, /*23*/ C,
                    /*24*/ C, /*25*/ S, /*26*/ E, /*27*/ S
                });

            // ---------------- JavaScript
            Add("javascript", "JavaScript", new string[] { ".js", ".mjs", ".cjs", ".jsx", ".ts", ".tsx" }, "cpp",
                new string[] {
                    "async await break case catch class const continue debugger default delete do else export extends false finally for from function get if import in instanceof let new null of return set static super switch this throw true try typeof undefined var void while with yield interface type enum implements namespace declare readonly public private protected abstract as keyof infer is any unknown never void number string boolean object symbol bigint",
                    "Array Object String Number Boolean Promise Map Set WeakMap WeakSet Date RegExp Error JSON Math console window document globalThis module exports require process Buffer Symbol Intl Proxy Reflect parseInt parseFloat isNaN setTimeout setInterval clearTimeout clearInterval fetch",
                    "console.log require module.exports window.document document.getElementById addEventListener querySelector querySelectorAll parseInt parseFloat JSON.stringify JSON.parse Object.keys Array.isArray Promise.all"
                },
                new string[] { "fold=1", "fold.comment=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ C, /*3*/ C, /*4*/ C, /*5*/ C, /*6*/ C, /*7*/ N, /*8*/ K, /*9*/ S, /*10*/ S, /*11*/ N,
                    /*12*/ P, /*13*/ O, /*14*/ V, /*15*/ S, /*16*/ S, /*17*/ S, /*18*/ C, /*19*/ C, /*20*/ C, /*21*/ C, /*22*/ S, /*23*/ C,
                    /*24*/ C, /*25*/ S, /*26*/ E, /*27*/ S
                });

            // ---------------- Go
            Add("go", "Go", new string[] { ".go" }, "cpp",
                new string[] {
                    "break default func interface select case defer go map struct chan else goto package switch const fallthrough if range type continue for import return var true false nil iota",
                    "bool byte complex64 complex128 error float32 float64 int int8 int16 int32 int64 rune string uint uint8 uint16 uint32 uint64 uintptr any comparable"
                },
                new string[] { "fold=1", "fold.comment=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ C, /*3*/ C, /*4*/ C, /*5*/ C, /*6*/ C, /*7*/ N, /*8*/ K, /*9*/ S, /*10*/ S, /*11*/ N,
                    /*12*/ P, /*13*/ O, /*14*/ T, /*15*/ S, /*16*/ S, /*17*/ S, /*18*/ C, /*19*/ C, /*20*/ C, /*21*/ C, /*22*/ S, /*23*/ C,
                    /*24*/ C, /*25*/ S, /*26*/ E, /*27*/ S
                });

            // ---------------- Rust
            Add("rust", "Rust", new string[] { ".rs" }, "rust",
                new string[] {
                    "alignof as async await be box break const continue crate do dyn else enum extern false fn for if impl in let loop macro match mod move mut offsetof once pri priv pub ref return self Self sizeof static struct super trait true type typeof unsafe unsized use virtual where while yield",
                    "bool char f32 f64 i16 i32 i64 i8 isize str u16 u32 u64 u8 usize String Vec Option Result Box",
                    "Self",
                    "println format vec panic assert assert_eq write writeln todo unimplemented unreachable cfg derive allow warn deny test"
                },
                new string[] { "fold=1", "fold.comment=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ C, /*3*/ C, /*4*/ C, /*5*/ N, /*6*/ K, /*7*/ T, /*8*/ K, /*9*/ F, /*10*/ K, /*11*/ K, /*12*/ K,
                    /*13*/ S, /*14*/ S, /*15*/ S, /*16*/ O, /*17*/ V, /*18*/ K, /*19*/ F, /*20*/ E, /*21*/ S, /*22*/ S, /*23*/ S, /*24*/ S,
                    /*25*/ P
                });

            // ---------------- CSS
            Add("css", "CSS", new string[] { ".css", ".scss", ".less" }, "css",
                new string[] {
                    "align-content align-items align-self all animation animation-delay animation-direction animation-duration animation-fill-mode animation-iteration-count animation-name animation-play-state animation-timing-function appearance aspect-ratio backdrop-filter backface-visibility background background-attachment background-blend-mode background-clip background-color background-image background-origin background-position background-repeat background-size border border-bottom border-bottom-left-radius border-bottom-right-radius border-collapse border-color border-image border-left border-radius border-right border-spacing border-style border-top border-top-left-radius border-top-right-radius border-width bottom box-shadow box-sizing break-after break-before break-inside caption-side caret-color clear clip clip-path color column-count column-gap column-rule column-span column-width columns content counter-increment counter-reset cursor direction display empty-cells filter flex flex-basis flex-direction flex-flow flex-grow flex-shrink flex-wrap float font font-display font-family font-feature-settings font-kerning font-size font-stretch font-style font-variant font-weight gap grid grid-area grid-auto-columns grid-auto-flow grid-auto-rows grid-column grid-column-end grid-column-gap grid-column-start grid-gap grid-row grid-row-end grid-row-gap grid-row-start grid-template grid-template-areas grid-template-columns grid-template-rows height hyphens inset isolation justify-content justify-items justify-self left letter-spacing line-height list-style list-style-image list-style-position list-style-type margin margin-bottom margin-left margin-right margin-top mask max-height max-width min-height min-width mix-blend-mode object-fit object-position opacity order orphans outline outline-color outline-offset outline-style outline-width overflow overflow-wrap overflow-x overflow-y overscroll-behavior padding padding-bottom padding-left padding-right padding-top page-break-after page-break-before page-break-inside perspective place-content place-items pointer-events position quotes resize right row-gap scroll-behavior scroll-margin scroll-padding scroll-snap-align scroll-snap-type shape-outside table-layout text-align text-align-last text-decoration text-decoration-color text-decoration-line text-decoration-style text-indent text-justify text-orientation text-overflow text-rendering text-shadow text-transform text-underline-offset top touch-action transform transform-origin transform-style transition transition-delay transition-duration transition-property transition-timing-function unicode-bidi user-select vertical-align visibility white-space widows width will-change word-break word-spacing word-wrap writing-mode z-index zoom src",
                    "hover active focus focus-visible focus-within visited link first-child last-child first-of-type last-of-type nth-child nth-of-type not root empty checked disabled enabled required optional placeholder-shown target has is where",
                    "px em rem vh vw vmin vmax ch ex cm mm in pt pc deg rad grad turn ms s fr auto none inherit initial unset block inline inline-block flex inline-flex grid inline-grid table table-cell table-row absolute relative fixed sticky static hidden visible solid dashed dotted double groove ridge inset outset bold bolder lighter normal italic oblique underline overline line-through center left right justify start end top bottom middle baseline nowrap wrap pre pre-wrap pre-line break-word pointer default move grab text e-resize all scroll contain cover repeat no-repeat repeat-x repeat-y space-between space-around space-evenly flex-start flex-end stretch",
                    "rgb rgba hsl hsla var calc url linear-gradient radial-gradient repeating-linear-gradient cubic-bezier translate translateX translateY translate3d rotate scale skew matrix min max clamp attr counter env",
                    "before after first-line first-letter selection placeholder marker backdrop file-selector-button part slotted",
                    "-webkit- -moz- -ms- -o- -webkit-transform -webkit-transition -webkit-appearance -webkit-box-shadow -webkit-backdrop-filter -webkit-line-clamp -moz-appearance",
                    "important"
                },
                new string[] { "fold=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ K, /*2*/ T, /*3*/ K, /*4*/ E, /*5*/ O, /*6*/ R, /*7*/ D, /*8*/ S, /*9*/ C, /*10*/ T, /*11*/ K, /*12*/ P,
                    /*13*/ S, /*14*/ S, /*15*/ R, /*16*/ A, /*17*/ R, /*18*/ K, /*19*/ D, /*20*/ K, /*21*/ K, /*22*/ K, /*23*/ V
                });

            // ---------------- HTML
            Add("html", "HTML", new string[] { ".html", ".htm", ".xhtml", ".shtml", ".vue" }, "hypertext",
                new string[] {
                    "a abbr address area article aside audio b base bdi bdo blockquote body br button canvas caption cite code col colgroup data datalist dd del details dfn dialog div dl dt em embed fieldset figcaption figure footer form h1 h2 h3 h4 h5 h6 head header hgroup hr html i iframe img input ins kbd label legend li link main map mark menu meta meter nav noscript object ol optgroup option output p param picture pre progress q rp rt ruby s samp script section select slot small source span strong style sub summary sup table tbody td template textarea tfoot th thead time title tr track u ul var video wbr svg path circle rect line g defs use",
                    "accept accept-charset accesskey action align alt async autocomplete autofocus autoplay bgcolor border charset checked cite class color cols colspan content contenteditable controls coords crossorigin data datetime decoding default defer dir dirname disabled download draggable enctype enterkeyhint for form formaction formenctype formmethod formnovalidate formtarget headers height hidden high href hreflang http-equiv id inert inputmode integrity is ismap itemprop kind label lang list loading loop low max maxlength media method min minlength multiple muted name novalidate open optimum pattern ping placeholder playsinline poster preload readonly referrerpolicy rel required reversed role rows rowspan sandbox scope selected shape size sizes slot span spellcheck src srcdoc srclang srcset start step style tabindex target title translate type usemap value width wrap xmlns viewBox fill stroke d",
                    "doctype html PUBLIC DOCTYPE"
                },
                new string[] { "fold=1", "fold.html=1", "fold.compact=0", "fold.comment=1" }, true,
                new int[] {
                    /*0*/ D, /*1*/ G, /*2*/ G, /*3*/ A, /*4*/ A, /*5*/ N, /*6*/ S, /*7*/ S, /*8*/ D, /*9*/ C, /*10*/ c, /*11*/ G, /*12*/ G, /*13*/ G,
                    /*14*/ D, /*15*/ P, /*16*/ P, /*17*/ C, /*18*/ P, /*19*/ S, /*20*/ C
                });

            // ---------------- XML
            Add("xml", "XML", new string[] { ".xml", ".xaml", ".xsd", ".xsl", ".xslt", ".svg", ".csproj", ".vbproj", ".config", ".manifest", ".plist", ".resx", ".props", ".targets", ".nuspec" }, "hypertext",
                new string[] {
                    "?xml version encoding standalone xmlns xsi schemaLocation noNamespaceSchemaLocation"
                },
                new string[] { "fold=1", "fold.xml=1", "fold.compact=0", "fold.comment=1" }, true,
                new int[] {
                    /*0*/ D, /*1*/ G, /*2*/ G, /*3*/ A, /*4*/ A, /*5*/ N, /*6*/ S, /*7*/ S, /*8*/ D, /*9*/ C, /*10*/ c, /*11*/ G, /*12*/ G, /*13*/ G,
                    /*14*/ D, /*15*/ P, /*16*/ P, /*17*/ C, /*18*/ P, /*19*/ S, /*20*/ C
                });

            // ---------------- JSON
            Add("json", "JSON", new string[] { ".json", ".jsonc", ".json5", ".webmanifest", ".geojson", ".ipynb" }, "json",
                new string[] { "true false null" },
                new string[] { "fold=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ N, /*2*/ S, /*3*/ E, /*4*/ R, /*5*/ S, /*6*/ C, /*7*/ C, /*8*/ O, /*9*/ S, /*10*/ S, /*11*/ K, /*12*/ K, /*13*/ E
                });

            // ---------------- Markdown
            Add("markdown", "Markdown", new string[] { ".md", ".markdown", ".mdown", ".mkd", ".mdx" }, "markdown",
                null,
                new string[] { "fold=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ D, /*2*/ B, /*3*/ B, /*4*/ M, /*5*/ M, /*6*/ H, /*7*/ H, /*8*/ H, /*9*/ H, /*10*/ H, /*11*/ H,
                    /*12*/ X, /*13*/ I, /*14*/ I, /*15*/ M, /*16*/ M, /*17*/ D, /*18*/ L, /*19*/ X, /*20*/ X, /*21*/ X
                });

            // ---------------- SQL
            Add("sql", "SQL", new string[] { ".sql", ".ddl", ".dml" }, "sql",
                new string[] {
                    "add all alter and any as asc authorization backup begin between by cascade case check column commit constraint create cross database default delete desc distinct drop else end escape except exists exec execute foreign from full grant group having in index inner insert intersect into is join key left like limit not null on or order outer primary procedure references rename replace restrict revoke right rollback row select set table then to top transaction trigger truncate union unique update use using values view when where with",
                    "int integer bigint smallint tinyint decimal numeric float real double money char varchar nvarchar text ntext date datetime datetime2 time timestamp bit binary varbinary blob boolean bool serial uuid json jsonb xml"
                },
                new string[] { "fold=1", "fold.comment=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ C, /*3*/ C, /*4*/ C, /*5*/ N, /*6*/ K, /*7*/ S, /*8*/ S, /*9*/ P, /*10*/ P, /*11*/ O, /*12*/ V, /*13*/ C,
                    /*14*/ C, /*15*/ C, /*16*/ T, /*17*/ C, /*18*/ C, /*19*/ c, /*20*/ c, /*21*/ c, /*22*/ c, /*23*/ V, /*24*/ O
                });

            // ---------------- Shell
            Add("bash", "Shell (Bash)", new string[] { ".sh", ".bash", ".zsh", ".ksh", ".profile", ".bashrc", ".zshrc", ".env" }, "bash",
                new string[] {
                    "if then else elif fi case esac for while until do done in function time coproc select return exit break continue local export readonly declare typeset unset shift source eval exec trap set alias unalias true false test",
                    "echo printf read cd pwd ls cp mv rm mkdir rmdir touch cat grep egrep sed awk cut sort uniq head tail wc find xargs chmod chown chgrp ln tar gzip gunzip zip unzip curl wget ssh scp rsync git make sudo su kill ps top df du mount umount sleep date env which type command less more diff patch tr tee basename dirname realpath"
                },
                new string[] { "fold=1", "fold.comment=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ E, /*2*/ C, /*3*/ N, /*4*/ K, /*5*/ S, /*6*/ S, /*7*/ O, /*8*/ V, /*9*/ c, /*10*/ V, /*11*/ S, /*12*/ P, /*13*/ S
                });

            // ---------------- PowerShell
            Add("powershell", "PowerShell", new string[] { ".ps1", ".psm1", ".psd1" }, "powershell",
                new string[] {
                    "begin break catch class continue data define do dynamicparam else elseif end enum exit filter finally for foreach from function hidden if in param process return static switch throw trap try until using var while workflow",
                    "Add-Content Add-Member Clear-Content Clear-Host Clear-Item Clear-Variable Compare-Object ConvertFrom-Json ConvertTo-Json Copy-Item ConvertFrom-Csv ConvertTo-Csv Format-List Format-Table Format-Wide Get-ChildItem Get-Command Get-Content Get-Date Get-Help Get-Item Get-Location Get-Member Get-Module Get-Process Get-Service Get-Variable Group-Object Import-Module Invoke-Command Invoke-Expression Invoke-WebRequest Invoke-RestMethod Measure-Object Move-Item New-Item New-Object Out-File Out-Null Out-String Read-Host Remove-Item Remove-Variable Rename-Item Select-Object Select-String Set-Content Set-Location Set-Variable Sort-Object Split-Path Start-Process Start-Sleep Stop-Process Tee-Object Test-Path Where-Object Write-Debug Write-Error Write-Host Write-Output Write-Verbose Write-Warning",
                    "cd dir ls gci gc cat type echo write cls clear cp copy mv move rm del ri ps kill man help select where sort foreach % ? tee",
                    "Get-Content Set-Content Add-Content Write-Host Write-Output Read-Host Get-ChildItem Test-Path Join-Path Split-Path"
                },
                new string[] { "fold=1", "fold.comment=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ S, /*3*/ S, /*4*/ N, /*5*/ V, /*6*/ O, /*7*/ V, /*8*/ K, /*9*/ F, /*10*/ T, /*11*/ F, /*12*/ V, /*13*/ C, /*14*/ C, /*15*/ S, /*16*/ S, /*17*/ C
                });

            // ---------------- Batch
            Add("batch", "Batch", new string[] { ".bat", ".cmd" }, "batch",
                new string[] {
                    "assoc attrib break bcdedit cacls call cd chcp chdir chkdsk chkntfs cls cmd color comp compact convert copy date del dir diskcomp diskcopy diskpart doskey echo endlocal erase exit fc find findstr for format fsutil ftype goto gpresult graftabl help hostname if ipconfig label md mkdir mklink mode more move net netsh openfiles path pause ping popd print prompt pushd rd recover reg rem ren rename replace rmdir robocopy route runas sc schtasks set setlocal shift shutdown sort start subst systeminfo taskkill tasklist time title tree type ver verify vol where wmic xcopy",
                    "do else exist defined errorlevel in not on off setlocal enabledelayedexpansion"
                },
                new string[] { "fold=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ K, /*3*/ S, /*4*/ P, /*5*/ K, /*6*/ V, /*7*/ O, /*8*/ E
                });

            // ---------------- YAML
            Add("yaml", "YAML", new string[] { ".yml", ".yaml" }, "yaml",
                new string[] { "true false yes no null on off True False Yes No Null TRUE FALSE YES NO NULL" },
                new string[] { "fold=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ R, /*3*/ K, /*4*/ N, /*5*/ c, /*6*/ P, /*7*/ S, /*8*/ E, /*9*/ O
                });

            // ---------------- INI / Properties
            Add("ini", "INI / Config", new string[] { ".ini", ".cfg", ".conf", ".properties", ".toml", ".editorconfig", ".gitconfig", ".reg", ".inf" }, "props",
                null,
                new string[] { "fold=1", "fold.compact=0" }, true,
                new int[] {
                    /*0*/ D, /*1*/ C, /*2*/ T, /*3*/ O, /*4*/ c, /*5*/ R
                });
        }

        private static LanguageDef Add(string id, string name, string[] exts, string lexer, string[] keywords, string[] props, bool canFold, int[] styleMap)
        {
            LanguageDef d = new LanguageDef();
            d.Id = id; d.Name = name; d.Extensions = exts ?? new string[0];
            d.LexerName = lexer; d.KeywordSets = keywords; d.Properties = props; d.CanFold = canFold; d.StyleMap = styleMap;
            All.Add(d);
            return d;
        }

        public static LanguageDef ById(string id)
        {
            if (!string.IsNullOrEmpty(id))
                foreach (LanguageDef d in All) if (string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase)) return d;
            return PlainText;
        }

        /// <summary>Detect a language from a file name and optional first line (shebang).</summary>
        public static LanguageDef Detect(string path, string firstLine)
        {
            if (!string.IsNullOrEmpty(path))
            {
                string fileName = Path.GetFileName(path).ToLowerInvariant();
                // well-known extension-less names (shell / config)
                if (fileName == "makefile" || fileName == "dockerfile" || fileName.StartsWith(".env")) return ById("bash");
                if (fileName == ".bashrc" || fileName == ".zshrc" || fileName == ".profile" || fileName == ".bash_profile") return ById("bash");
                if (fileName == ".gitconfig" || fileName == ".editorconfig") return ById("ini");

                string ext = Path.GetExtension(fileName);
                if (!string.IsNullOrEmpty(ext))
                {
                    foreach (LanguageDef d in All)
                        foreach (string e in d.Extensions)
                            if (string.Equals(e, ext, StringComparison.OrdinalIgnoreCase)) return d;

                    // generic config-style "*.properties" etc. and special cases
                    if (ext == ".mjs" || ext == ".cjs") return ById("javascript");
                    if (ext == ".ps1xml") return ById("xml");
                }
            }
            if (!string.IsNullOrEmpty(firstLine) && firstLine.StartsWith("#!"))
            {
                string l = firstLine.ToLowerInvariant();
                if (l.Contains("python")) return ById("python");
                if (l.Contains("node")) return ById("javascript");
                if (l.Contains("pwsh") || l.Contains("powershell")) return ById("powershell");
                if (l.Contains("sh") || l.Contains("bash") || l.Contains("zsh")) return ById("bash");
            }
            return PlainText;
        }

        public static LanguageDef Detect(string path) { return Detect(path, null); }

        public static string FileDialogFilter()
        {
            string all = "";
            foreach (LanguageDef d in All)
            {
                if (d.Extensions == null || d.Extensions.Length == 0) continue;
                string patterns = "";
                foreach (string e in d.Extensions)
                {
                    // keep the really common ones in the combined filter
                    if (e == ".reg" || e == ".props" || e == ".targets" || e == ".nuspec" || e == ".ipynb" || e == ".geojson" || e == ".me" || e == ".nfo") continue;
                    if (patterns.Length > 0) patterns += ";";
                    patterns += "*" + e;
                }
                if (patterns.Length > 0) all += (all.Length > 0 ? ";" : "") + patterns;
            }
            return "All Files (*.*)|*.*|Common Text & Code Files|" + all + "|" +
                   "Text Files (*.txt)|*.txt|Markdown (*.md)|*.md|Python (*.py)|*.py|Web (*.html;*.css;*.js;*.json)|*.html;*.htm;*.css;*.js;*.json|C / C++ (*.c;*.h;*.cpp)|*.c;*.h;*.cpp;*.cc;*.hpp|C# (*.cs)|*.cs|Java (*.java)|*.java|Go (*.go)|*.go|Rust (*.rs)|*.rs|SQL (*.sql)|*.sql|Shell (*.sh)|*.sh|PowerShell (*.ps1)|*.ps1|Batch (*.bat;*.cmd)|*.bat;*.cmd|YAML (*.yml;*.yaml)|*.yml;*.yaml|INI / Config (*.ini;*.cfg;*.conf;*.toml)|*.ini;*.cfg;*.conf;*.toml|XML (*.xml)|*.xml|Log Files (*.log)|*.log";
        }
    }
}
