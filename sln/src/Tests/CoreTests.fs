module CoreTests

open FSharp.ViewEngine
open System.Text
open System.IO
open System.Globalization
open System.Web
open System.Text.RegularExpressions
open Expecto
open type Html
open type Htmx
open type Alpine
open type Svg
open type TailwindElements

module String =
    let replace (oldValue:string) (newValue:string) (s:string) = s.Replace(oldValue, newValue)
    let clean (s:string) = Regex.Replace(s, @"\s{2,}|\r|\n|\r\n", "")

module ViewEngineApi =
    open type Html
    open type Htmx
    open type Alpine
    open type Svg
    open type TailwindElements

    let buildDocument () =
        html {
            _lang "en"
            head {
                title { "Test" }
                meta { _charset "utf-8" }
                link { _href "/css/compiled.css"; _rel "stylesheet" }
            }
            body {
                _class "bg-gray-50"
                div {
                    _id "page"
                    _class [ "flex"; "flex-col" ]
                    h1 { _hxGet "/hello"; _hxTarget "#page"; "Hello" }
                    h1 { _hxGet "/world"; _hxTarget "#page"; "World" }
                }
                br
                div {
                    _xShow "showContent"
                    h2 { "Content" }
                    p { "Some content" }
                    raw "<p>Some more content</p>"
                    pre {
                        _class "language-html"
                        code {
                            _class "language-html"
                            text "<p>Even more content</p>"
                        }
                    }
                    ul {
                        li { "One" }
                        li { "Two" }
                    }
                    a {
                        _href "https://github.com/meiermade/FSharp.ViewEngine"
                        _class "rounded-lg text-gray-800 font-semibold flex items-center gap-3 p-1"
                        svg {
                            _viewBox "0 0 24 24"
                            _class "h-6 w-6 fill-current"
                            path {
                                _fillRule "evenodd"
                                _clipRule "evenodd"
                                _d "M12 2C6.477 2 2 6.463 2 11.97c0 4.404 2.865 8.14 6.839 9.458.5.092.682-.216.682-.48 0-.236-.008-.864-.013-1.695-2.782.602-3.369-1.337-3.369-1.337-.454-1.151-1.11-1.458-1.11-1.458-.908-.618.069-.606.069-.606 1.003.07 1.531 1.027 1.531 1.027.892 1.524 2.341 1.084 2.91.828.092-.643.35-1.083.636-1.332-2.22-.251-4.555-1.107-4.555-4.927 0-1.088.39-1.979 1.029-2.675-.103-.252-.446-1.266.098-2.638 0 0 .84-.268 2.75 1.022A9.607 9.607 0 0 1 12 6.82c.85.004 1.705.114 2.504.336 1.909-1.29 2.747-1.022 2.747-1.022.546 1.372.202 2.386.1 2.638.64.696 1.028 1.587 1.028 2.675 0 3.83-2.339 4.673-4.566 4.92.359.307.678.915.678 1.846 0 1.332-.012 2.407-.012 2.734 0 .267.18.577.688.48 3.97-1.32 6.833-5.054 6.833-9.458C22 6.463 17.522 2 12 2Z"
                            }
                        }
                        raw "Documentation"
                    }
                    elSelect {
                        _name "status"
                        _value "active"
                        button {
                            _type "button"
                            elSelectedContent { "Active" }
                        }
                        elOptions {
                            _popover
                            elOption { _value "active"; "Active" }
                            elOption { _value "inactive"; "Inactive" }
                            elOption { _value "archived"; "Archived" }
                        }
                    }
                }
            }
        }

// language=HTML
let expectedHtml = """
<!DOCTYPE html>
<html lang="en">
    <head>
        <title>Test</title>
        <meta charset="utf-8">
        <link href="/css/compiled.css" rel="stylesheet">
    </head>
    <body class="bg-gray-50">
        <div id="page" class="flex flex-col">
            <h1 hx-get="/hello" hx-target="#page">Hello</h1>
            <h1 hx-get="/world" hx-target="#page">World</h1>
        </div>
        <br>
        <div x-show="showContent">
            <h2>Content</h2>
            <p>Some content</p>
            <p>Some more content</p>
            <pre class="language-html">
                <code class="language-html">
                    &lt;p&gt;Even more content&lt;/p&gt;
                </code>
            </pre>
            <ul>
                <li>One</li>
                <li>Two</li>
            </ul>
            <a href="https://github.com/meiermade/FSharp.ViewEngine" class="rounded-lg text-gray-800 font-semibold flex items-center gap-3 p-1">
                <svg viewBox="0 0 24 24" class="h-6 w-6 fill-current">
                    <path fill-rule="evenodd" clip-rule="evenodd" d="M12 2C6.477 2 2 6.463 2 11.97c0 4.404 2.865 8.14 6.839 9.458.5.092.682-.216.682-.48 0-.236-.008-.864-.013-1.695-2.782.602-3.369-1.337-3.369-1.337-.454-1.151-1.11-1.458-1.11-1.458-.908-.618.069-.606.069-.606 1.003.07 1.531 1.027 1.531 1.027.892 1.524 2.341 1.084 2.91.828.092-.643.35-1.083.636-1.332-2.22-.251-4.555-1.107-4.555-4.927 0-1.088.39-1.979 1.029-2.675-.103-.252-.446-1.266.098-2.638 0 0 .84-.268 2.75 1.022A9.607 9.607 0 0 1 12 6.82c.85.004 1.705.114 2.504.336 1.909-1.29 2.747-1.022 2.747-1.022.546 1.372.202 2.386.1 2.638.64.696 1.028 1.587 1.028 2.675 0 3.83-2.339 4.673-4.566 4.92.359.307.678.915.678 1.846 0 1.332-.012 2.407-.012 2.734 0 .267.18.577.688.48 3.97-1.32 6.833-5.054 6.833-9.458C22 6.463 17.522 2 12 2Z"></path>
                </svg>
                Documentation
            </a>
            <el-select name="status" value="active">
                <button type="button">
                    <el-selectedcontent>Active</el-selectedcontent>
                </button>
                <el-options popover>
                    <el-option value="active">Active</el-option>
                    <el-option value="inactive">Inactive</el-option>
                    <el-option value="archived">Archived</el-option>
                </el-options>
            </el-select>
        </div>
    </body>
</html>
"""

[<Tests>]
let tests =
  testList "Core Tests" [
    test "ViewEngine should render html document" {
        let actual = ViewEngineApi.buildDocument() |> Render.toHtmlDocString
        Expect.equal (String.clean actual) (String.clean expectedHtml) "Rendered HTML should match expected"
    }

    test "Void elements render without closing tag" {
        let actual = br |> Render.toString
        Expect.equal actual "<br>" "br"
        let actual2 = hr |> Render.toString
        Expect.equal actual2 "<hr>" "hr"
        let actual3 = (img { _src "/logo.png"; _alt "logo" }) |> Render.toString
        Expect.equal actual3 "<img src=\"/logo.png\" alt=\"logo\">" "img with attrs"
        let actual4 = (br { _class "clear-both" }) |> Render.toString
        Expect.equal actual4 "<br class=\"clear-both\">" "br with global attrs"
    }

    test "Regular element with no children renders open and close tags" {
        let actual = div {} |> Render.toString
        Expect.equal actual "<div></div>" "empty div"
    }

    test "Regular element with text child and no attrs" {
        let actual = span { "hello" } |> Render.toString
        Expect.equal actual "<span>hello</span>" "span with text"
    }

    test "raw bypasses encoding, text encodes" {
        let rawResult = raw "<b>hi</b>" |> Render.toString
        Expect.equal rawResult "<b>hi</b>" "raw passes through"
        let textResult = div { text "<b>hi</b>" } |> Render.toString
        Expect.equal textResult "<div>&lt;b&gt;hi&lt;/b&gt;</div>" "text encodes"
    }

    test "Element builders compose direct and yielded collections in source order" {
        let array = [| span { "array-1" }; span { "array-2" } |]
        let list = [ span { "list-1" }; span { "list-2" } ]
        let sequence = seq { span { "sequence-1" }; span { "sequence-2" } }

        let direct =
            div {
                span { "start" }
                array
                list
                sequence
                Seq.empty<HtmlElement>
                span { "end" }
            }
            |> Render.toString

        let yielded =
            div {
                yield! array
                yield! list
                yield! sequence
                yield! Seq.empty<HtmlElement>
            }
            |> Render.toString

        Expect.equal direct "<div><span>start</span><span>array-1</span><span>array-2</span><span>list-1</span><span>list-2</span><span>sequence-1</span><span>sequence-2</span><span>end</span></div>" "direct collections"
        Expect.equal yielded "<div><span>array-1</span><span>array-2</span><span>list-1</span><span>list-2</span><span>sequence-1</span><span>sequence-2</span></div>" "yielded collections"
    }

    test "Element builder snapshots side-effecting collection inputs once" {
        let mutable enumerations = 0
        let children =
            seq {
                enumerations <- enumerations + 1
                yield span { "One" }
                yield span { "Two" }
            }

        let element = div { children }
        Expect.equal enumerations 1 "collection is enumerated while building"
        Expect.equal (Render.toString element) "<div><span>One</span><span>Two</span></div>" "first render"
        Expect.equal (Render.toString element) "<div><span>One</span><span>Two</span></div>" "second render"
        Expect.equal enumerations 1 "rendering does not re-enumerate the collection"
    }

    test "Fragments compose text, elements, collections, control flow, and nested fragments without a wrapper" {
        let render isReady =
            fragment {
                "<&"
                [ span { "One" } ]
                yield! [| Html.comment "safe note"; span { "Two" } |]
                for value in [ "Three"; "Four" ] do
                    span { value }
                if isReady then
                    strong { "Ready" }
                else
                    em { "Waiting" }
                Html.fragment { span { "Nested" } }
                Seq.empty<HtmlElement>
            }
            |> Render.toString

        Expect.equal (render true) "&lt;&amp;<span>One</span><!--safe note--><span>Two</span><span>Three</span><span>Four</span><strong>Ready</strong><span>Nested</span>" "true branch"
        Expect.equal (render false) "&lt;&amp;<span>One</span><!--safe note--><span>Two</span><span>Three</span><span>Four</span><em>Waiting</em><span>Nested</span>" "false branch"
        Expect.equal (fragment {} |> Render.toString) "" "empty fragment"
    }

    test "Fragments snapshot collections and support all render targets" {
        let mutable enumerations = 0
        let children =
            seq {
                enumerations <- enumerations + 1
                yield span { "One" }
                yield span { "Two" }
            }
        let nodes = fragment { children }
        let expected = "<span>One</span><span>Two</span>"

        Expect.equal enumerations 1 "collection is enumerated while building"
        Expect.equal (Render.toString nodes) expected "first render"
        Expect.equal (Render.toString nodes) expected "second render"
        Expect.equal enumerations 1 "rendering does not re-enumerate the collection"

        let builder = StringBuilder("prefix:")
        Render.writeToStringBuilder builder nodes
        Expect.equal (builder.ToString()) ("prefix:" + expected) "StringBuilder target"

        use writer = new StringWriter()
        Render.writeToTextWriter writer nodes
        Expect.equal (writer.ToString()) expected "TextWriter target"
        Expect.equal (Render.toUtf8Bytes nodes |> Encoding.UTF8.GetString) expected "UTF-8 target"
        Expect.throwsT<System.ArgumentException> (fun () -> Html.comment "invalid -- comment" |> ignore) "comments reject invalid double hyphens"
    }

    test "Comments reject markup-escaping delimiters and retain ordinary text" {
        for value in [ null; "invalid -- comment"; "trailing-"; "><script>alert(1)</script>"; "-><img src=x onerror=alert(1)>" ] do
            Expect.throwsT<System.ArgumentException> (fun () -> Html.comment value |> ignore) "invalid comment must fail before rendering"
        for value in [ ""; "safe > note"; "- safe"; "<script>not executable</script>" ] do
            Expect.equal (Html.comment value |> Render.toString) ("<!--" + value + "-->") "valid comment stays intact"
    }

    test "Html.empty (NoopElement) renders nothing" {
        let actual = div { empty } |> Render.toString
        Expect.equal actual "<div></div>" "empty renders nothing"
    }

    test "EmptyAttr is silently dropped (boolean false)" {
        let actual = input { _hidden false; _disabled false; _required false } |> Render.toString
        Expect.equal actual "<input>" "no attrs when all false"
    }

    test "Boolean attributes render when true, omit when false" {
        let actual = input { _hidden true; _disabled true; _required true; _checked true } |> Render.toString
        Expect.stringContains actual "hidden" "hidden present"
        Expect.stringContains actual "disabled" "disabled present"
        Expect.stringContains actual "required" "required present"
        Expect.stringContains actual "checked" "checked present"
        let actual2 = input { _hidden false; _disabled false } |> Render.toString
        Expect.isFalse (actual2.Contains("hidden")) "hidden absent"
        Expect.isFalse (actual2.Contains("disabled")) "disabled absent"
    }

    test "_class with string seq joins with spaces" {
        let actual = div { _class [ "a"; "b"; "c" ] } |> Render.toString
        Expect.equal actual "<div class=\"a b c\"></div>" "class list joined"
    }

    test "_data custom data attribute" {
        let actual = div { _data ("foo", "bar"); _data "baz" } |> Render.toString
        Expect.stringContains actual "data-foo=\"bar\"" "data with value"
        Expect.stringContains actual "data-baz" "data without value"
    }

    test "Attribute values are HTML encoded" {
        let actual =
            div {
                _title "\"Tom & Jerry's <tag>\""
                _data ("json", """{"key":"<value>&"}""")
            }
            |> Render.toString

        Expect.equal
            actual
            "<div title=\"&quot;Tom &amp; Jerry&#39;s &lt;tag&gt;&quot;\" data-json=\"{&quot;key&quot;:&quot;&lt;value&gt;&amp;&quot;}\"></div>"
            "attribute values should be encoded without changing their browser-decoded values"
    }

    test "Encoding handles null and malformed text" {
        let nullText = div { Html.text null } |> Render.toString
        Expect.equal nullText "<div></div>" "null text should render as empty"

        let nullAttribute = div { _attr ("data-value", null) } |> Render.toString
        Expect.equal nullAttribute "<div data-value=\"\"></div>" "null attribute values should render as empty"

        let malformedSurrogates = div { Html.text "\uD800x\uDC00" } |> Render.toString
        Expect.equal malformedSurrogates "<div>�x�</div>" "malformed surrogates should use replacement characters"
    }

    test "Encoding handles large values" {
        let value = System.String('&', 10_000)
        let actual = div { _attr ("data-value", value) } |> Render.toString
        let encodedValue = value.Replace("&", "&amp;")
        let expected = $"<div data-value=\"{encodedValue}\"></div>"
        Expect.equal actual expected "large attribute values should be fully encoded"
    }

    test "Numeric attributes use invariant formatting" {
        let originalCulture = CultureInfo.CurrentCulture

        try
            CultureInfo.CurrentCulture <- CultureInfo.GetCultureInfo("de-DE")

            let actual =
                meter {
                    _min 1.5
                    _max 2.5
                    _high 2.25
                    _low 1.25
                    _optimum 1.75
                }
                |> Render.toString

            Expect.equal
                actual
                "<meter min=\"1.5\" max=\"2.5\" high=\"2.25\" low=\"1.25\" optimum=\"1.75\"></meter>"
                "numeric attributes should be culture-independent"
        finally
            CultureInfo.CurrentCulture <- originalCulture
    }

    test "Living Standard HTML attributes render correctly" {
        let actual =
            div {
                _abbr "summary"
                _acceptCharset "UTF-8"
                _allowfullscreen true
                _alpha true
                _as "script"
                _autocapitalize "sentences"
                _autocorrect "on"
                _blocking "render"
                _closedby "any"
                _color "#ffffff"
                _colorspace "display-p3"
                _command "show-modal"
                _commandfor "dialog-id"
                _objectData "/document.pdf"
                _headingoffset 2
                _headingreset true
                _hreflang "en"
                _httpEquiv "refresh"
                _imagesizes "100vw"
                _imagesrcset "/image-2x.png 2x"
                _nomodule true
                _ping "/analytics"
                _playsinline true
                _shadowrootclonable true
                _shadowrootcustomelementregistry true
                _shadowrootdelegatesfocus true
                _shadowrootmode "open"
                _shadowrootserializable true
                _shadowrootslotassignment "named"
                _span 2
                _srcdoc "<p>Embedded</p>"
                _writingsuggestions false
            }
            |> Render.toString

        Expect.equal
            actual
            "<div abbr=\"summary\" accept-charset=\"UTF-8\" allowfullscreen alpha as=\"script\" autocapitalize=\"sentences\" autocorrect=\"on\" blocking=\"render\" closedby=\"any\" color=\"#ffffff\" colorspace=\"display-p3\" command=\"show-modal\" commandfor=\"dialog-id\" data=\"/document.pdf\" headingoffset=\"2\" headingreset hreflang=\"en\" http-equiv=\"refresh\" imagesizes=\"100vw\" imagesrcset=\"/image-2x.png 2x\" nomodule ping=\"/analytics\" playsinline shadowrootclonable shadowrootcustomelementregistry shadowrootdelegatesfocus shadowrootmode=\"open\" shadowrootserializable shadowrootslotassignment=\"named\" span=\"2\" srcdoc=\"&lt;p&gt;Embedded&lt;/p&gt;\" writingsuggestions=\"false\"></div>"
            "all attributes should use their standard serialized names"
    }

    test "WAI-ARIA 1.2 attributes render correctly" {
        let actual =
            div {
                _ariaActivedescendant "option-1"
                _ariaAutocomplete "list"
                _ariaColcount "4"
                _ariaColindex "2"
                _ariaColspan "1"
                _ariaDetails "details-id"
                _ariaErrormessage "error-id"
                _ariaFlowto "next-id"
                _ariaKeyshortcuts "Control+S"
                _ariaLevel "2"
                _ariaMultiline "true"
                _ariaMultiselectable "false"
                _ariaOrientation "vertical"
                _ariaOwns "owned-id"
                _ariaPosinset "2"
                _ariaReadonly "true"
                _ariaRelevant "additions text"
                _ariaRowcount "10"
                _ariaRowindex "3"
                _ariaRowspan "2"
                _ariaSetsize "5"
                _ariaSort "ascending"
                _aria ("extension", "custom")
            }
            |> Render.toString

        Expect.equal
            actual
            "<div aria-activedescendant=\"option-1\" aria-autocomplete=\"list\" aria-colcount=\"4\" aria-colindex=\"2\" aria-colspan=\"1\" aria-details=\"details-id\" aria-errormessage=\"error-id\" aria-flowto=\"next-id\" aria-keyshortcuts=\"Control+S\" aria-level=\"2\" aria-multiline=\"true\" aria-multiselectable=\"false\" aria-orientation=\"vertical\" aria-owns=\"owned-id\" aria-posinset=\"2\" aria-readonly=\"true\" aria-relevant=\"additions text\" aria-rowcount=\"10\" aria-rowindex=\"3\" aria-rowspan=\"2\" aria-setsize=\"5\" aria-sort=\"ascending\" aria-extension=\"custom\"></div>"
            "ARIA attributes should use their standard serialized names"
    }

    test "WAI-ARIA 1.3 draft helpers render encoded text" {
        let actual =
            div {
                _ariaBraillelabel "Next"
                _ariaBrailleroledescription "Slide"
                _ariaColindextext "B"
                _ariaDescription "Read & edit"
                _ariaRowindextext "Subtotal"
            }
            |> Render.toString

        Expect.equal actual
            "<div aria-braillelabel=\"Next\" aria-brailleroledescription=\"Slide\" aria-colindextext=\"B\" aria-description=\"Read &amp; edit\" aria-rowindextext=\"Subtotal\"></div>"
            "ARIA text uses the standard attribute names and HTML escaping"
    }

    test "Boolean ARIA overloads render true and false values" {
        let actual =
            div {
                _ariaAtomic true
                _ariaBusy false
                _ariaChecked true
                _ariaCurrent false
                _ariaDisabled true
                _ariaExpanded false
                _ariaHaspopup true
                _ariaHidden false
                _ariaInvalid true
                _ariaModal false
                _ariaMultiline true
                _ariaMultiselectable false
                _ariaPressed true
                _ariaReadonly false
                _ariaRequired true
                _ariaSelected false
            }
            |> Render.toString

        Expect.equal
            actual
            "<div aria-atomic=\"true\" aria-busy=\"false\" aria-checked=\"true\" aria-current=\"false\" aria-disabled=\"true\" aria-expanded=\"false\" aria-haspopup=\"true\" aria-hidden=\"false\" aria-invalid=\"true\" aria-modal=\"false\" aria-multiline=\"true\" aria-multiselectable=\"false\" aria-pressed=\"true\" aria-readonly=\"false\" aria-required=\"true\" aria-selected=\"false\"></div>"
            "boolean ARIA values should remain explicit"
    }

    test "selectedcontent element renders correctly" {
        let actual = selectedcontent { "Current option" } |> Render.toString
        Expect.equal actual "<selectedcontent>Current option</selectedcontent>" "selectedcontent"
    }

    test "Custom element builders el and elVoid" {
        let actual = (Html.el "my-component") { _id "c1"; "content" } |> Render.toString
        Expect.equal actual "<my-component id=\"c1\">content</my-component>" "custom regular element"
        let actual2 = (Html.elVoid "my-void") { _id "v1" } |> Render.toString
        Expect.equal actual2 "<my-void id=\"v1\">" "custom void element"
    }

    test "title uses regular computation-expression syntax" {
        let bare = title { "My Page" } |> Render.toString
        let qualified = Html.title { _lang "en"; "My Page" } |> Render.toString
        Expect.equal bare "<title>My Page</title>" "bare title builder"
        Expect.equal qualified "<title lang=\"en\">My Page</title>" "qualified title builder"
    }

    test "fragment and title expose only the canonical builder API" {
        let publicStatic = System.Reflection.BindingFlags.Public ||| System.Reflection.BindingFlags.Static
        let publicInstance = System.Reflection.BindingFlags.Public ||| System.Reflection.BindingFlags.Instance
        Expect.isNotNull (typeof<Html>.GetProperty("fragment", publicStatic)) "fragment builder property"
        Expect.isNotNull (typeof<Html>.GetProperty("title", publicStatic)) "title builder property"
        Expect.isNull (typeof<Html>.GetProperty("titleBuilder", publicStatic)) "old title builder property"
        Expect.isFalse (typeof<Html>.GetMethods(publicStatic) |> Array.exists (fun methodInfo -> methodInfo.Name = "fragment" || methodInfo.Name = "title")) "old factory methods"

        let acceptsAttribute =
            typeof<FragmentBuilder>.GetMethods(publicInstance)
            |> Array.filter (fun methodInfo -> methodInfo.Name = "Yield")
            |> Array.collect (fun methodInfo -> methodInfo.GetParameters())
            |> Array.exists (fun parameter -> parameter.ParameterType = typeof<HtmlAttribute>)
        Expect.isFalse acceptsAttribute "fragment builder must reject attributes"
    }

    test "For iteration in builder" {
        let items = [ "a"; "b"; "c" ]
        let actual = ul { for item in items do li { item } } |> Render.toString
        Expect.equal actual "<ul><li>a</li><li>b</li><li>c</li></ul>" "for iteration"
    }

    test "3+ attributes exercises attrRest branch" {
        let actual = div { _id "x"; _class "y"; _style "z"; _title "w" } |> Render.toString
        Expect.equal actual "<div id=\"x\" class=\"y\" style=\"z\" title=\"w\"></div>" "4 attrs"
    }

    test "3+ children exercises childRest branch" {
        let actual = div { span { "a" }; span { "b" }; span { "c" } } |> Render.toString
        Expect.equal actual "<div><span>a</span><span>b</span><span>c</span></div>" "3 children"
    }

    test "3+ attrs on void element exercises attrRest branch" {
        let actual = input { _id "x"; _class "y"; _name "z"; _type "text" } |> Render.toString
        Expect.equal actual "<input id=\"x\" class=\"y\" name=\"z\" type=\"text\">" "4 attrs on void"
    }

    test "Render.toHtmlDocString prepends DOCTYPE" {
        let actual = html { body { "hi" } } |> Render.toHtmlDocString
        Expect.isTrue (actual.StartsWith("<!DOCTYPE html>")) "starts with doctype"
        Expect.stringContains actual "<html><body>hi</body></html>" "contains html"
    }

    test "StringBuilderPool reuse works across multiple renders" {
        let r1 = div { "first" } |> Render.toString
        let r2 = div { "second" } |> Render.toString
        Expect.equal r1 "<div>first</div>" "first render"
        Expect.equal r2 "<div>second</div>" "second render (reused pool)"
    }

    test "HtmlEncode should match HttpUtility.HtmlEncode" {
        let inputs =
            [
                ""
                "plain"
                "<tag>"
                "Tom & Jerry"
                "\"quote\" and 'apostrophe'"
                "accent \u00E9"
                "emoji \U0001F600"
                "mix <&> \u00E9 \U0001F600"
            ]

        for input in inputs do
            let expected = HttpUtility.HtmlEncode(input)

            let actual =
                let sb = StringBuilder()
                let el = TextElement(input)
                el.Render(sb)
                sb.ToString()

            Expect.equal actual expected $"HtmlEncode should match HttpUtility for input: {input}"
    }
  ]
