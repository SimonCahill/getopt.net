# getop.net changelog

# v1.2.1

## Security and robustness fixes
These change the results of existing `GetOpt` code for the inputs described.

 - Empty arguments no longer end parsing and silently discard the rest of the input. They are returned as operands after `--` or when `ShortOpts` begins with `-`, and skipped otherwise.
 - Empty lines and comments in parameter files are skipped instead of ending parsing.
 - Parameter files which reference themselves now raise a `ParseException` instead of crashing or never finishing. Each parser reads at most 256 files and 16 Mi characters.
 - Repeated short flags such as `-vv` no longer throw `IndexOutOfRangeException`.
 - The `ShortOpts` mode prefix, `:` and `;` are no longer accepted as options.
 - A short option missing its argument is consumed, so `IgnoreMissingArgument` no longer causes an infinite loop.
 - A second `--` is returned as an operand. Options from parameter files are still parsed when `--` follows the file reference.
 - Colons inside option values are preserved when Windows conventions are enabled; `--url=C:\a` no longer becomes `C=\a`.
 - `POSIXLY_CORRECT` and the `+` prefix no longer discard arguments after an option's value. The first operand ends option parsing, and it and all remaining arguments are returned as `NonOptChar`. A `-` prefix takes precedence over `POSIXLY_CORRECT`.

# v1.2.0
Version 1.2.0 adds optional typed C# APIs alongside the existing getopt API.

## Changes
 - Added `getopt.net.Typed.ParserBuilder<T>` for fluent property binding and `CommandLine` for attribute-based parsing.
 - Added `CliOption`, `CliCommand` and `CliArguments` attributes with equivalent fluent declarations.
 - Added typed command models, required option presence, repeated values and invariant-culture conversion.
 - Added reusable parsers, input-array isolation, `Parse`/`TryParse` and structured input errors.
 - Added typed help generation with optional short aliases and the existing `HelpTextConfig`.
 - Preserved existing getopt APIs, CLI conventions, .NET Framework 4.6/.NET 8 targets and build workflows.

# v1.1.0
Version 1.1.0 adds optional, backwards-compatible support for main commands and their getopt-style subcommands.

## Changes
 - Added `MainCommand`, `GetOpt.Commands` and `GetOpt.SelectedCommand` for command-aware applications.
 - Added opt-in, culture-independent case-insensitive matching for commands and long options.
 - Added command spelling suggestions through `CommandMisspeltException` and `CommandNotFoundException`.
 - Extended generated help with command usage and indented subcommand listings.
 - Added command parsing, casing, suggestion and help-generation tests.

# v1.0.1
Version 1.0.1 introduces non-breaking bug fixes and improvements to the library.

# v1.0.2
Version 1.0.2 corrects handling of non-option arguments and unknown options.

## Changes
 - Non-option arguments no longer throw when `IgnoreInvalidOptions` is disabled
 - Unknown GNU, Windows, and PowerShell options are correctly rejected or ignored
 - Option lookups now return `null` when no configured option matches
 - Added regression tests for invalid options and non-option arguments

# v1.0.1
Version 1.0.1 introduces non-breaking bug fixes and improvements to the library.

## Changes
 - Shortopt string generation now supports prefixes (`+` and `-`). See `ToShortOptString()`
 - Shortopt string generation now no longer returns a nullable string
 - Help text generation is significantly improved:
    - Long descriptions now correctly align
    - Descriptions align correctly now
    - Alignments are now done with spaces instead of tabs
 - If a missing argument is detected, `optArg` is set to the value of the option currently being parsed
 - Removed redundant code/tidied code up *slightly*
 - Added/fixed tests
 - Removed support for legacy dotnet versions. **.net framework is NOT affected!**

# v1.0.0
Version 1.0.0 introduces a non-breaking feature; the dynamic creation of help menus.

## Changes
 - getopt.net now generates a dynamic help text.
    - Added customisable extension method which can be used to dynamically generate help texts.

# v0.9.1
Version 0.9.1 introduces a non-breaking change which allows creating a shortopt string from an array of long options.

## Changes
 - Added extension method Option[].ToShortOptString()
 - Updated tests

# v0.9.0
Version 0.9.0 introduces a non-breaking change which fixes a bug in paramfiles.

## Changes
 - Paramfiles now support comments.
 - Comments are only supported at the beginning of lines
 - Comments are denoted by a preceeding `#`

# v0.8.1
Version 0.8.1 introduces a non-breaking change which allows for more than 255 possible values for long options.

## Changes
 - Option struct now contains an Int32 for its Value property
    - An override constructor was added to allow for backwards-compatiblity.

# v0.8.0

Version 0.8.0 introduces a non-breaking change which enables support for paramfiles!

Some applications, notably GCC, use paramfiles as a way to pass a large amount of options and arguments to an application.
Paramfiles are line-separated lists of arguments and can be enabled by setting `AllowParamFiles = true`.
Each line in the paramfile will be parsed as if it were passed directly to getopt.net!
To allow Powershell or Windows conventions, you will still need to enable `AllowWindowsConventions` or `AllowPowershellConventions` respectively.

## Changes
 - Added support for paramfiles
 - Updated reference implementations

# v0.7.0

Version 0.7.0 introduces a non-breaking change which enables support for Powershell-style options!
Check out the wiki/README for more information!

## Changes
 - Added support for Powershell-style options!

# v0.6.0

Version 0.6.0 introduces a non-breaking change which enabled support for optional short-opt arguments!
Check out the wiki/README for more info!

## Changes
  - Added support for optional short args!


# v0.5.1

## Changes
 - Added new property to completely enable or disable exceptions
 - This change does **NOT** affect the way the `IgnoreXXX` properties work!

# v0.5.0

## Changes
 - Added support for Windows-style command-line options!

# v0.4.0
This release introduces a potentially breaking change!

## Changes:
 - Removed support for `Flag` property in `Option`


# v0.3.1
This is a minor release related to #11.

## Changes:

 - DoubleDashStopsParsing is now default true.
 - Bumped up version to 0.3.1

# v0.3.0

 - Added check to determine whether 0x01 must be returned, depending on whether or not `ShortOpts[0] == '-'`.
 - Added check to determine if parsing should stop, depending on whether or not `ShortOpts[0] == '+'`.
 - If `IgnoreInvalidOptions` is `true` and `MustReturnChar1()` returns `true`, then `NonOptChar` is returned.
 - Previously private `const`s are now public
 - If a non-option string is encountered and `IgnoreInvalidOptions` is `true`, `outOptArg` is set to the value of the non-option string.
 - Updated and refactored MSTests
 - Corrected false behavior where encountering "--" would immediately stop GetNextOpt
   - the correct behavior is to simply stop parsing options, but still return `0x01` and `outOptArg` contains the value of the argument passed
 - bumped up library version

## Issues fixed

This PR fixes #8.

# v0.2.0b
 - Bugfix patch
 - Fixes index out of bounds exception when looping through arguments


# v0.1.0b
 - Initial release
 - Implements full functionality of getopt
