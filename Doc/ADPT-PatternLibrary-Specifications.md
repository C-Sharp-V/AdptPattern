# Assembly Documentation Parser Tool - Pattern Library - Specifications

This is the specification document for the pattern library that is part of the Assembly Documentation Parser Tool (ADPT).

## Summary

This section is informative only. It provides some context.

The library is an OS-agnostic C# assembly, built for .NET 10 and .NET Standard 2.0, that provides classes and methods to load and check lists of patterns, and to convert exception descriptions into conditions with these patterns.

The documentation of C# types and members typically comes from XML files formatted according to [Annex D of the C# language definition][csharp-definition-annex-d]. Among the tags this document defines is the `exception` tag, which includes a description. By matching this description with known patterns and the names of parameters, it can be converted into the text of a C# boolean expression, used in preconditions in C#V code contracts.

The library is used by:
+ The [ADPT core library][adpt-core-spec], which converts the documentation file of an assembly to a code contract, and converts exception descriptions with the patterns of this library.
+ The [C#V analyzer][analyzer-spec], which can find that an `<exception>` element of the source code can be written as a `<precondition>` element, and offer to write it. The analyzer runs in the compiler: this is why the library is also built for .NET Standard 2.0, and why it depends neither on the core library nor on the data model.

## Architecture

The library provides the following classes:
+ `PatternFile` and `PatternEntry`: these classes hold the content of a pattern file, as read from a stream.
+ `PatternList`: this class holds a checked list of patterns, converts descriptions with it, and provides the default list.

All classes are grouped in the `CSharpV.Adpt.Pattern` namespace.

The library is built for .NET 10 and for .NET Standard 2.0, with the same behavior. For .NET Standard 2.0, it depends on the `System.Text.Json`, `System.Collections.Immutable` and `System.Memory` packages:
+ The version of `System.Collections.Immutable` is 9.0.0 or lower. A compiler loads its own version of the assemblies it uses, for itself and for the analyzers, and version 5.3 of Roslyn, the oldest version supported by the analyzer, uses version 9.0.0.
+ The version of `System.Text.Json` is 10.0 or higher, for the options used to read pattern files (see the [`LoadAsync` Method](#loadasync-method) section).

Note that not every compiler provides `System.Text.Json`: an analyzer that uses the library may have to include it. This is specified by the analyzer.

### Versioning

This is the specification of version 1.0 of the pattern library. Version 1.0 contains the pattern lists and the conversion of exception descriptions of version 7.0 of the core library, which no longer contains them since version 8.0, and the default list of the command line application, which no longer contains one.

Future versions of the specification must update the version number as follows:
+ If features are added, only the minor version number is incremented.
+ If existing features are modified or removed, the major version number is incremented, and the minor version number is reset to zero.

The content of the default list (see the [Default List](#default-list) section) is a feature: adding entries increments the minor version number, and modifying or removing entries increments the major version number, since it changes the result of a conversion with the default list.

## Overall Specifications

The following considerations apply:
+ The objects of the classes of the library are immutable. Their methods and properties, and the static methods and properties of the classes, are thread-safe: they can be called concurrently, from any thread, including on the same instance.
+ A callback given to a method is called on the thread that called the method, before the method returns. If the callback throws, the exception is not caught.
+ Unless specified otherwise, all reference types, including `String`, are non-nullable. If a null reference is passed to a public method, the method throws `ArgumentNullException`.
+ Unless specified otherwise, matching two strings is done using ordinal string comparison.

All names for parameters or members are provided in PascalCase format for simplicity. This doesn't preclude the actual name casing in the implementation. For example, camelCase is a usual choice for parameters. This specification doesn't attempt to enforce casing.

## Pattern Lists

A pattern list associates patterns with conditions. The conversion compares the pattern obtained from an exception description with the patterns of a list, as specified in the [Converting Descriptions To Conditions](#converting-descriptions-to-conditions) section. These patterns are called the known patterns.

The library provides a default list (see the [Default List](#default-list) section), but a client can use its own. A pattern list is usually read from a pattern file, in two steps:
+ `PatternFile.LoadAsync` reads the file, and returns its content without checking it. It throws if the file cannot be read as a pattern file.
+ `PatternList.TryCreate` normalizes and checks this content, reports each problem found to a callback, and returns a `PatternList` object if there is none.

### Pattern File Format

A pattern file is a JSON document, encoded in UTF-8, with or without a byte order mark. For example:

```json
{
  "FormatVersion": "1.0",
  "Patterns": [
    { "Pattern": "<paramref name=\"|P1|\"/> is null.", "Condition": "|P1| is not null" },
    { "Pattern": "<paramref name=\"|P1|\"/> or <paramref name=\"|P2|\"/> is negative.", "Condition": "|P1| >= 0 && |P2| >= 0" }
  ]
}
```

The root is an object with two properties:
+ `FormatVersion`: a string, the version of the format. The format specified here is version 1.0, and the only supported value is `"1.0"`.
+ `Patterns`: an array, possibly empty, of objects called entries.

Each entry is an object with two properties, both strings:
+ `Pattern`: the pattern, written as `TryConvert` returns it (see the [Converting Descriptions To Conditions](#converting-descriptions-to-conditions) section), so that it can be copied from the patterns that a client prints, such as those printed by the `PrintPatternsAsync` method of the core library. Parameters are written `<paramref name="|Pn|"/>`, where `n` is a number greater than zero, and the receiver `<paramref name="|R|"/>`. The numbers can be written in any order: they are renumbered when the list is created.
+ `Condition`: the condition, a C# boolean expression in which `|Pn|` and `|R|` stand for the parameters and the receiver referenced in the pattern.

Property names are case-sensitive. A missing property, a property that is not listed above, a property that appears more than once in the same object, and a value of the wrong type, including `null`, are errors. Comments (`//` and `/* */`) and a comma after the last item of an object or an array are allowed.

### `PatternFile` And `PatternEntry` Classes

These classes are public and only contain properties and static methods. All properties are set when an instance is created, and cannot be modified later.

The `PatternFile` class has the following properties:
+ `FormatVersion`: a string. Its default value is the empty string.
+ `Patterns`: an immutable array of `PatternEntry` objects. Its default value is an empty array, and a default `ImmutableArray` value is replaced with an empty array.

The `PatternEntry` class has the following properties:
+ `Pattern`: a string. Its default value is the empty string.
+ `Condition`: a string. Its default value is the empty string.

Setting a string property to `null` throws `ArgumentNullException`. A static `PatternFile.Empty` instance has the default values.

These classes hold the content of a pattern file as it is read: any value is accepted, and nothing is normalized or checked. A client can also create a `PatternFile` object in code, without a file.

#### `LoadAsync` Method

`PatternFile.LoadAsync` is a static method that reads a pattern file. It takes the following parameters:
+ `Stream`: the stream containing the pattern file.
+ An optional cancellation token, whose default value is `CancellationToken.None`.

It returns a `Task<PatternFile>`. The exceptions it throws, including those of the validation of arguments, are stored in the returned task, as for any C# `async` method, and are thrown when the task is awaited.

The stream does not have to be seekable. It is read once, from its current position to its end, and is not disposed. Its content is deserialized with `System.Text.Json`, with options set by the library.

The method throws:
+ `ArgumentNullException` if `Stream` is `null`.
+ `JsonException` if the content is not valid JSON, or does not follow the format specified in the [Pattern File Format](#pattern-file-format) section. The message gives the location of the error, as `System.Text.Json` writes it.
+ `JsonException` if the root is `null`. The message is `The pattern file is null.`
+ `JsonException` if `FormatVersion` is not `"1.0"`. The message is `Unsupported pattern file format version '<version>'.`, where `<version>` is replaced with the value of `FormatVersion`.
+ `JsonException` if an entry is `null`. The message is `Patterns[<index>]: the entry is null.`, where `<index>` is replaced with the index of the first `null` entry, starting at zero and formatted with the invariant culture. `System.Text.Json` does not report this case itself, since it does not apply nullable annotations to the items of a collection.

These checks are made in this order, and the first that fails throws.

Exceptions thrown when reading the stream are not caught. The cancellation token is passed to the reads of the stream: when cancellation is requested, the method throws `OperationCanceledException`, or another exception derived from it, as soon as a read observes it.

The values of the entries are not checked: an empty pattern, for instance, is not an error at this step.

#### `LoadDefaultAsync` Method

`PatternFile.LoadDefaultAsync` is a static method that reads the default list (see the [Default List](#default-list) section). Its only parameter is an optional cancellation token, whose default value is `CancellationToken.None`.

It returns a `Task<PatternFile>`, whose result is the content of the default list, as `LoadAsync` returns it for this file. Each call returns a new `PatternFile` object. As for `LoadAsync`, the exceptions it throws are stored in the returned task.

The default list is part of the library: reading it never fails, except when canceled. The cancellation token is used as for `LoadAsync`.

This method is meant for a client that combines the default list with its own entries. For example, a client can create a `PatternFile` object whose `Patterns` member holds the entries of the default list followed by its own, and give it to `PatternList.TryCreate`. An entry of the client with the same normalized pattern as an entry of the default list is then reported as a problem. A client that only needs the default list uses `PatternList.Default`.

### `PatternList` Class

This class is public. A `PatternList` object is immutable, and always valid: its entries have been normalized and checked as specified below. A static `PatternList.Empty` instance holds no entry.

It has one instance property, `Count`, the number of entries.

#### `Default` Property

`PatternList.Default` is a static property: the pattern list of the default list (see the [Default List](#default-list) section).

The list is created the first time the property is read, with `PatternList.TryCreate`, from the content that `LoadDefaultAsync` returns. The same object is then returned each time the property is read. Reading the property never throws. The first read blocks the calling thread while the default list is read.

#### `TryCreate` Method

`PatternList.TryCreate` is a static method that creates a pattern list from the content of a pattern file. It takes the following parameters:
+ `File`: a `PatternFile` object.
+ `ReportProblem`: an `Action<string>` callback, called with a message for each problem found.
+ `List`: an `out` parameter, the created list.

The method normalizes then checks each entry of `File.Patterns`, in order, and reports each problem found to `ReportProblem`: all the problems of an entry are reported, in the order of the checks below, before those of the next entry. It never throws for an invalid entry. If the callback throws, the exception is not caught.

If no problem is found, the method returns `true`, and `List` holds the normalized entries, in the order of `File.Patterns`. Otherwise it returns `false`, and `List` is `PatternList.Empty`. An empty `Patterns` array is not a problem: the method returns `true` and an empty list.

`File.FormatVersion` is not checked: `LoadAsync` has already done it, and a `PatternFile` created in code does not need one.

#### Normalization

In this section, a placeholder is either `|R|`, or `|Pn|` where `n` is a decimal number greater than zero, written without leading zeros.

Each entry that is not `null` is normalized as follows:
+ The pattern is trimmed, then processed as a description in the [Patterns](#patterns) section, up to the formatting normalization included. The parameters are the placeholders of the form `|Pn|` that are the name of a `<paramref>` element of the pattern, and the receiver is `|R|`. As a consequence, these `<paramref>` elements are written `<paramref name="|Pn|"/>`, the numbers follow the order of first appearance, the `<see langword>` elements of supported keywords are replaced, and whitespace is normalized. The result is the normalized pattern, in canonical form, and each placeholder `|Pn|` of the original pattern is assigned a new number.
+ The condition is trimmed, and each occurrence of a placeholder `|Pn|` that was assigned a new number is replaced with the placeholder of this number. All occurrences are replaced at once: a placeholder written by a replacement is not replaced again. `|R|` is unchanged. Other whitespace in the condition is kept, since it can be part of a string literal.

For example, the entry with pattern `<paramref name="|P2|" /> is greater than <paramref name="|P1|"/>.` and condition `|P2| <= |P1|` is normalized to the pattern `<paramref name="|P1|"/> is greater than <paramref name="|P2|"/>.` and the condition `|P1| <= |P2|`.

#### Checks

Each entry is checked as follows. Each failed check is a problem, reported with the message given, where `<index>` is replaced with the index of the entry in `File.Patterns`, starting at zero and formatted with the invariant culture:
+ The entry must not be `null`: `Patterns[<index>]: the entry is null.` A `PatternFile` object created in code can contain a `null` entry, unlike one returned by `LoadAsync`. Such an entry is not normalized, and the other checks are not made for it.
+ The normalized pattern must not be empty: `Patterns[<index>]: the pattern is empty.`
+ The normalized condition must not be empty: `Patterns[<index>]: the condition is empty.`
+ If the normalized pattern is not empty, each placeholder of the condition must be in the pattern. A placeholder `|Pn|` is in the pattern if it was assigned a new number, and `|R|` if the normalized pattern contains `<paramref name="|R|"/>`. Each placeholder that is not is reported once, in order of first appearance in the condition, as written in the file: `Patterns[<index>]: the condition uses '<placeholder>', which is not in the pattern.`
+ If the normalized pattern is not empty, it must be different from the normalized pattern of each previous entry: `Patterns[<index>]: the pattern is the same as in Patterns[<first>].`, where `<first>` is replaced with the index of the first entry with the same normalized pattern.

The following are not checked:
+ The condition is not validated as C# code.
+ A placeholder of the pattern that the condition does not use is not a problem.
+ A `<paramref>` element whose name is not a placeholder is kept as is. Such a pattern only matches a description that references the same name, which is then neither a parameter nor the receiver. Since such an element is not normalized, in the pattern or in the description, it must be written as `TryConvert` returns it: `<paramref name="other" />`, with the space that the documentation file has before `/>`.

### Default List

The default list is the file `AdptPattern/DefaultPatterns.json` of the source code, with format version `1.0`, embedded in the library as a resource. Its entries are written in canonical form. They are not listed in this document: the file is the reference.

The default list includes the known patterns of version 3.0 of the core library, renumbered in canonical form: with the default list, every exception converted by this version is converted to the same condition. The other entries are frequent patterns of the documentation of the .NET runtime.

The file follows the format specified in the [Pattern File Format](#pattern-file-format) section, and `PatternList.TryCreate` reports no problem for its content. A test of the library checks both.

The name of the resource is not part of the API: clients read the default list with `PatternFile.LoadDefaultAsync` or `PatternList.Default`.

## Converting Descriptions To Conditions

### `TryConvert` Methods

`TryConvert` is an instance method of `PatternList` with two overloads, which differ by the type of their first parameter. It takes the following parameters:
+ `Description`: the description to convert, a string or an `XElement` object, as specified below.
+ `IsParameter`: a `Func<string, bool>` callback, which tells whether a name is that of a parameter.
+ `Receiver`: a string, the name of the receiver, or the empty string if there is none. A receiver is the parameter of an extension block, for a member of this block.
+ `Pattern`: an `out` parameter, a string, the pattern obtained from the description.
+ `Condition`: an `out` parameter, a string, the condition obtained from the description if its pattern matches a known pattern, and the empty string otherwise.

The known patterns are the patterns of the list on which the method is called. The method returns `true` if the pattern matches a known pattern, and `false` otherwise. `Pattern` is set in both cases.

In the overload that takes a string, `Description` is the text of the description, as it is written in the documentation file between the start and end tags of the element, including child tags and with XML escaping. For example: `<paramref name="text"/> is <see langword="null"/>.` The text is trimmed before it is converted.

In the overload that takes an `XElement` object, `Description` is an element, typically an `<exception>` element, whose content is converted. Its child nodes are each written with `XNode.ToString(SaveOptions.DisableFormatting)`, and the results are concatenated. This text is then converted as by the overload that takes a string. The name and the attributes of the element are ignored. This is how the core library reads an exception description from the documentation file. A Roslyn analyzer can obtain the same element by parsing the documentation comment of a symbol as returned by `ISymbol.GetDocumentationCommentXml`, which is written as in the documentation file.

The method throws `ArgumentNullException` if `Description`, `IsParameter` or `Receiver` is `null`. It does not check that names are valid identifiers: a name is that of a parameter if `IsParameter` returns `true` for it, and that of the receiver if it is `Receiver`.

### Patterns

The description is scanned from start to end for occurrences of `<paramref name="name"/>`. `IsParameter` is called with the name of each occurrence, in order of appearance. If it returns `true`, the occurrence is replaced with `<paramref name="|Pn|"/>`, where `n` numbers the parameter in order of first appearance in the description, starting at one: the first parameter referenced is `|P1|`, the second distinct parameter referenced is `|P2|`, and so on. The position of the parameter in the method does not matter. A parameter referenced several times is replaced with the same number each time, and two distinct parameters never have the same number. The parameter assigned to each number is kept for the substitution in the condition (see below). For example, in a method `Copy(byte[] buffer, int offset, int count)`, the description `<paramref name="offset"/> or <paramref name="count"/> is negative.` becomes `<paramref name="|P1|"/> or <paramref name="|P2|"/> is negative.`, with `offset` assigned to 1, `count` assigned to 2, and no number for `buffer`.

If `Receiver` is not empty, each occurrence whose name is not that of a parameter and is `Receiver` is replaced with `<paramref name="|R|"/>`. The receiver is not numbered: in `Repeat(int count)`, a member of `extension(string s)`, the description `<paramref name="s"/> or <paramref name="count"/> is invalid.` becomes `<paramref name="|R|"/> or <paramref name="|P1|"/> is invalid.`. A name that is both that of a parameter and that of the receiver is therefore treated as a parameter.

An occurrence of `<paramref>` whose name is neither that of a parameter nor the receiver is left unchanged.

Any whitespace between `"` and `/>` in the description is discarded before trying to find the corresponding parameter or receiver. Other formatting that would be a valid `paramref` element in the documentation, such as a line break, is not supported.

Then, each occurrence of `<see langword="keyword"/>` where `"keyword"` is either `"true"`, `"false"` or `"null"` is replaced with `true`, `false` and `null`, respectively. For example, `<see langword="true"/>` is replaced with `true`.

Any whitespace between `"` and `/>` in the description is discarded when considering occurrences of `<see langword`. Other formatting that would be a valid `see` element in the documentation, such as a line break, is not supported.

Note that names that are neither parameters nor the receiver, and unsupported keywords, result in incomplete replacement, and when compared to known patterns (see below) will never match, unless a known pattern contains the same element. This is expected, only well-documented methods -- and only a limited set of keywords -- are supported.

All replacements are repeated to replace all existing occurrences, not just the first.

Once `paramref` and `see langword` have been replaced, formatting is normalized:
+ All line breaks are replaced with a single whitespace.
+ All contiguous occurrences of whitespace are replaced with a single whitespace.
+ The result is trimmed on both sides.

The result is a (normalized) sentence, now called a pattern, returned in `Pattern`. An empty description gives an empty pattern, which never matches a known pattern, since a known pattern is never empty.

A pattern is in canonical form when the numbers of its `|Pn|` placeholders, taken in order of first appearance, are 1, 2, 3 and so on, without gaps. A pattern obtained from a description is in canonical form, unless the description contains a placeholder as text, such as `|P2|`. Note that a `<paramref>` element whose name is a placeholder, such as `<paramref name="|P2|"/>`, is not replaced unless `IsParameter` returns `true` for it or it is the receiver, and keeps the space that the documentation file has before `/>`, so it never matches a known pattern. The known patterns are in canonical form, since `PatternList.TryCreate` renumbers them.

### Matching

The pattern is compared to the known patterns, using ordinal string comparison. Since the known patterns are distinct, at most one of them is equal to the pattern.

A known pattern that contains `|R|` is only considered if `Receiver` is not empty. Without a receiver, a description can only produce such a pattern if it contains `|R|` as text, for a known pattern such as `|R| is wrong.`, and there is no name to substitute for `|R|` in the condition. Likewise, a known pattern that contains `|Pn|` is only considered if a parameter was assigned to number `n`.

If the pattern matches a known pattern that is considered, the method returns `true`, and `Condition` is the condition associated with this known pattern, in which:
+ Any occurrence of `|Pn|` is replaced with the name of the parameter assigned to number `n`.
+ Any occurrence of `|R|` is replaced with `Receiver`.

For example, if the description is `<paramref name="buffer"/> is null.`, and the known patterns include `<paramref name="|P1|"/> is null.` with the condition `|P1| is not null`, this pattern is found and the condition reads `buffer is not null`, whatever the position of `buffer` among the parameters of the method.

When the parameter or receiver name is a keyword, as listed by the `keyword` production in the [*Keywords* section of the C# language definition][csharp-definition-keywords], the substitution adds a `@` prefix: if the parameter name is `class` then the resulting condition is `@class is not null`. Contextual keywords are not prefixed.

Otherwise, the method returns `false`, and `Condition` is the empty string.

[adpt-core-spec]: https://github.com/C-Sharp-V/AdptCore/blob/master/Doc/ADPT-CoreLibrary-Specifications.md
[analyzer-spec]: https://github.com/C-Sharp-V/Analyzer/blob/master/Doc/Analyzer-Specification.md
[csharp-definition-annex-d]: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/documentation-comments
[csharp-definition-keywords]: https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/language-specification/lexical-structure#644-keywords
