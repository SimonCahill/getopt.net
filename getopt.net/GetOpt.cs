namespace getopt.net {

    using System.Collections.Generic;
    using System.IO;
    using System.Text;
    using System.Text.RegularExpressions;

    /// <summary>
    /// GetOpt-like class for handling getopt-like command-line arguments in .net.
    ///
    /// This class contains all the properties and logic required for parsing getopt-like command-line arguments.
    ///
    /// A detailled description of the usage of this class can be found in the <see href="https://github.com/SimonCahill/getopt.net/wiki" />.
    /// </summary>
    public partial class GetOpt {

        /// <summary>
        /// The character that is returned when an option is missing a required argument.
        /// </summary>
        public const char MissingArgChar    = '?';

        /// <summary>
        /// The character that is returned when an invalid option is returned.
        /// </summary>
        public const char InvalidOptChar    = '!';

        /// <summary>
        /// The character that is returned when a non-option value is encountered and it is not the argument to an option.
        /// </summary>
        public const char NonOptChar        = (char)1;

        /// <summary>
        /// This is the string getopt.net looks for when <see cref="DoubleDashStopsParsing" /> is enabled.
        /// </summary>
        public const string DoubleDash      = "--";

        /// <summary>
        /// A single dash character.
        /// This is the character that is searched for, when parsing POSIX-/GNU-like options.
        /// </summary>
        public const char SingleDash        = '-';

        /// <summary>
        /// A single slash.
        /// This is the char that is searched for when parsing arguments with the Windows convention.
        /// </summary>
        public const char SingleSlash       = '/';

        /// <summary>
        /// The argument separator used by Windows.
        /// </summary>
        public const char WinArgSeparator   = ':';

        /// <summary>
        /// The argument separator used by POSIX / GNU getopt.
        /// </summary>
        public const char GnuArgSeparator   = '=';

        /// <summary>
        /// The regex used by <see cref="ArgumentSplitter"/> to split arguments into a key-value pair.
        /// </summary>
        public const string ArgSplitRegex   = @"([\s]|[=])";

        /// <summary>
        /// A single "at" character.
        /// This character is used when <see cref="AllowParamFiles"/> is enabled, to determine whether or not a param file has been passed to getopt.net.
        /// </summary>
        public const char SingleAtSymbol    = '@';

        /// <summary>
        /// An optional list of long options to go with the short options.
        /// </summary>
        public Option[] Options { get; set; } = Array.Empty<Option>();

        /// <summary>
        /// The short opts to use.
        /// </summary>
        public string? ShortOpts { get; set; }

        /// <summary>
        /// Gets or sets the optional top-level commands supported by the application.
        /// </summary>
        public MainCommand[] Commands { get; set; } = Array.Empty<MainCommand>();

        /// <summary>
        /// Gets the command selected while parsing, or <code>null</code> before command selection.
        /// </summary>
        public MainCommand? SelectedCommand { get; private set; }

        /// <summary>
        /// Gets or sets whether command and long-option names are matched without regard to case.
        /// Short options remain case-sensitive. Default: <code>false</code>.
        /// </summary>
        public bool CaseInsensitiveMatching { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether or not "--" stops parsing.
        /// Default: <code >true</code>
        /// </summary>
        public bool DoubleDashStopsParsing { get; set; } = true;

        /// <summary>
        /// Stores the mutable input buffer, which can be rewritten during parsing and expanded by parameter files.
        /// </summary>
        private string[] m_appArgs = Array.Empty<string>();

        /// <summary>
        /// The most parameter files a single parser will expand. Bounds files which repeatedly reference each other.
        /// </summary>
        private const int MaxParamFiles = 256;

        /// <summary>
        /// The most characters a single parser will read from all parameter files together.
        /// </summary>
        private const int MaxParamFileCharacters = 16 * 1024 * 1024;

        /// <summary>
        /// Regions of the input buffer which came from parameter files, in ascending order.
        /// </summary>
        private readonly List<ParamFileRegion> m_paramFileRegions = new();

        /// <summary>
        /// Operands held back until the options from already referenced parameter files have been parsed.
        /// </summary>
        private readonly List<string> m_deferredOperands = new();

        /// <summary>
        /// Counts the parameter files expanded so far, including repeated references to the same file.
        /// </summary>
        private int m_paramFileCount;
        /// <summary>
        /// Counts the characters read so far from all parameter files, including skipped lines.
        /// </summary>
        private int m_paramFileCharacters;

        /// <summary>
        /// Gets or sets the arguments to parse.
        /// </summary>
        /// <remarks>
        /// Parsing can rewrite this array and parameter-file expansion can replace it with a larger array.
        /// Assigning a new array does not reset the cursor or command state; use a fresh parser for a new invocation.
        /// </remarks>
        public string[] AppArgs {
            get => m_appArgs;
            set {
                m_appArgs = value;
                m_paramFileRegions.Clear();
                m_deferredOperands.Clear();
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether or not to only parse short options.
        /// Default: <code >false</code>
        /// </summary>
        public bool OnlyShortOpts { get; set; } = false;

        /// <summary>
        /// Gets or sets whether empty input elements are accepted instead of throwing.
        /// Default: <code  >true</code>
        /// </summary>
        /// <remarks>
        /// Accepted empty strings are returned as operands after parsing has stopped, or when <see cref="ShortOpts"/> begins with '-'.
        /// Otherwise they are skipped. They never end parsing.
        /// </remarks>
        public bool IgnoreEmptyOptions { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether or not to ignore missing arguments.
        /// Default: <code >false</code>
        /// </summary>
        /// <remarks >
        /// If this is set to <code >true</code> and a required argument is missing, '?' will be returned.
        /// </remarks>
        public bool IgnoreMissingArgument { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether or not invalid arguments should be ignored or not.
        /// Default: <code >true</code>
        /// </summary>
        /// <remarks >
        /// If this is set to <code >true</code> and an unknown option is found, then '!' will be returned.
        /// Non-option arguments are returned according to the configured parsing mode and do not cause an exception.
        /// </remarks>
        public bool IgnoreInvalidOptions { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether or not empty <see cref="AppArgs"/> are ignored or throw an exception.
        /// Default: <code >true</code>
        /// </summary>
        public bool IgnoreEmptyAppArgs { get; set; } = true;

        /// <summary>
        /// Gets or sets a value indicating whether or not option parsing shall stop or not.
        /// Default: <code >false</code>
        /// </summary>
        /// <remarks >
        /// When this is set to <code >true</code>, all remaining arguments in AppArgs will be returned without being parsed.
        /// </remarks>
        public bool StopParsingOptions { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether or not Windows argument conventions are allowed.
        /// Default: <code >false</code>
        /// </summary>
        /// <remarks >
        /// By convention, Windows-like options begin with a slash (/).
        /// Options with arguments are separated by a colon ':'.
        /// </remarks>
        public bool AllowWindowsConventions { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether or not Powershell-style arguments are allowed.
        /// This option doesn't conflict with the GNU/POSIX or Windows-style argument parsing and is simply an addition.
        /// </summary>
        /// <remarks >
        /// This option is disabled by default.
        ///
        /// Powershell-style arguments are similar to GNU/POSIX long options, however they begin with a single dash (-).
        /// </remarks>
        public bool AllowPowershellConventions { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether or not parameter files are accepted as a valid form of input.
        ///
        /// Parameter files are known from some software, such as GCC.
        /// A param file can be passed as <code>@/path/to/file</code>.
        /// </summary>
        /// <remarks >
        /// Param files must follow certain rules, in order to be accepted by getopt.net.
        ///
        ///  - Param files MUST be text files, the file ending doesn't matter.
        ///  - The contents of the file MUST be split by \n (newlines).
        ///  - each line must be an argument acceptable by getopt.net, depending on the options set.
        ///    - i.e. to accept Windows-convention arguments, <see cref="AllowWindowsConventions"/> must be enabled
        ///    - to accept Powershell-convention arguments, <see cref="AllowPowershellConventions"/> must be enabled
        ///  - paramfile arguments (`@/path/to/file`) may be added in addition to any other arguments!
        ///  - empty lines and lines beginning with '#' are skipped.
        ///  - files may reference other files, but not themselves. At most 256 files and 16 Mi characters are read per parser.
        ///
        /// Whoever supplies the arguments chooses which files are read, and their contents can appear in results.
        /// Do not enable this in privileged applications which accept arguments from untrusted users.
        /// </remarks>
        public bool AllowParamFiles { get; set; } = false;

        /// <summary>
        /// Gets or sets the aggregate ignore flags for empty input, empty options, missing arguments and invalid options.
        /// Structural errors such as attempting long-option parsing without definitions can still throw.
        /// </summary>
        /// <value>True when all ignore flags are enabled; assigning false clears every ignore flag.</value>
        public bool AllExceptionsDisabled {
            get => IgnoreEmptyAppArgs && IgnoreEmptyOptions && IgnoreMissingArgument && IgnoreInvalidOptions && IgnoreEmptyAppArgs;
            set => IgnoreEmptyAppArgs = IgnoreEmptyOptions = IgnoreMissingArgument = IgnoreInvalidOptions = IgnoreEmptyAppArgs = value;
        }

        /// <summary>
        /// Gets the current index of the app arguments being parsed.
        /// </summary>
        public int CurrentIndex => m_currentIndex;

        /// <summary>
        /// Default constructor; it is recommended to use this constructor
        /// and to use brace-initialiser-lists to instantiate/configure each instance of this object.
        /// </summary>
        public GetOpt() { }

        /// <summary>
        /// Specialised constructor.
        /// </summary>
        /// <param name="appArgs">The arguments passed to the application.</param>
        /// <param name="shortOpts">Short aliases, with a colon for required values, a semicolon for optional values and an optional mode prefix.</param>
        /// <param name="options">Long-option definitions and fallback argument modes for short aliases.</param>
        public GetOpt(string[] appArgs, string shortOpts, params Option[] options) {
            AppArgs = appArgs;
            ShortOpts = shortOpts;
            Options = options;
        }

        /// <summary>
        /// The current index while traversing <see cref="AppArgs" />
        /// </summary>
        protected int m_currentIndex = 0;

        /// <summary>
        /// The current position in a multi-option string such as "-xvzRf" when parsing short options.
        /// </summary>
        protected int m_optPosition = 1; // this applies to short opts only, where [0] == '-'

        /// <summary>
        /// Gets the selected command's long options, or global options before command selection.
        /// </summary>
        private Option[] ActiveOptions => SelectedCommand?.Options ?? Options;

        /// <summary>
        /// Gets the selected command's short-option specification, falling back to the global specification when it is null.
        /// </summary>
        private string? ActiveShortOpts => SelectedCommand?.ShortOpts ?? ShortOpts;

        /// <summary>
        /// Gets the invariant-culture comparison selected for command and long-option names.
        /// </summary>
        private StringComparison NameComparison => CaseInsensitiveMatching ? StringComparison.InvariantCultureIgnoreCase : StringComparison.InvariantCulture;

        /// <summary>
        /// Compiled Regex.
        /// </summary>
        /// <returns>A pre-compiled and optimised regular expression object.</returns>
#if NET7_0_OR_GREATER
        [GeneratedRegex(ArgSplitRegex, RegexOptions.IgnoreCase | RegexOptions.Compiled)]
        protected static partial Regex ArgumentSplitter();
#else
        protected static Regex ArgumentSplitter() => new(ArgSplitRegex, RegexOptions.IgnoreCase | RegexOptions.Compiled);
#endif

        /// <summary>
        /// Resets the option position to 1.
        /// </summary>
        protected void ResetOptPosition() => m_optPosition = 1;

        /// <summary>
        /// Gets a value indicating whether or not non-options should be handled as if they were the argument of an option with the character code 1.
        /// </summary>
        /// <remarks >
        /// From the getopt man page:
        ///
        /// > If the first character of optstring is '-', then each nonoption
        /// > argv-element is handled as if it were the argument of an option
        /// > with character code 1.  (This is used by programs that were
        /// > written to expect options and other argv-elements in any order
        /// > and that care about the ordering of the two.)
        /// </remarks>
        /// <returns>True when the active short-option specification begins with a minus sign; false otherwise.</returns>
        protected bool MustReturnChar1() => ActiveShortOpts?.Length > 0 && ActiveShortOpts[0] == '-';

        /// <summary>
        /// Checks whether the active short-option specification or POSIXLY_CORRECT enables the engine's POSIX stop condition.
        /// </summary>
        /// <returns>True when the active specification starts with a plus sign, or POSIXLY_CORRECT is present and the specification doesn't start with a minus sign.</returns>
        /// <remarks>When true, the first operand and everything after it are returned as <see cref="NonOptChar"/>.</remarks>
        protected bool MustStopParsing() => !MustReturnChar1() && (ActiveShortOpts?.Length > 0 && ActiveShortOpts[0] == '+' || Environment.GetEnvironmentVariable("POSIXLY_CORRECT") is not null);

        /// <summary>
        /// Gets the next option in the list.
        /// </summary>
        /// <param name="outOptArg">Out var; the argument for the option (if applicable).</param>
        /// <returns>
        /// A short alias or long-option identifier, -1 at the end of input, or an error/operand sentinel.
        /// Ignored unknown options return <see cref="InvalidOptChar"/>; ignored missing values return <see cref="MissingArgChar"/>.
        /// Operands return <see cref="NonOptChar"/> in in-order, POSIX or post-double-dash mode and <see cref="InvalidOptChar"/> otherwise.
        /// </returns>
        /// <exception cref="ParseException">A nonignored input error or an invalid parser configuration is encountered.</exception>
        /// <exception cref="CommandMisspeltException">An unknown command has plausible spelling suggestions and invalid options are not ignored.</exception>
        /// <exception cref="CommandNotFoundException">An unknown command has no plausible suggestions and invalid options are not ignored.</exception>
        /// <remarks>Consumes state on this instance. A bare command updates <see cref="SelectedCommand"/> without returning a separate command token.</remarks>
        public int GetNextOpt(out string? outOptArg) {
            if (AppArgs.Length == 0) {
                if (!IgnoreEmptyAppArgs) {
                    throw new ParseException("No arguments found for parsing!");
                } else {
                    outOptArg = null;
                    return -1;
                }
            }

            outOptArg = null; // pre-set this here so we don't have to set it during every condition

            // Tokens which produce no result are consumed iteratively, so input length cannot exhaust the stack.
            while (true) {
                if (CurrentIndex >= AppArgs.Length) {
                    if (m_deferredOperands.Count == 0) { return -1; }

                    BeginOperands(CurrentIndex);
                    continue;
                }

                var token = AppArgs[CurrentIndex];
                if (string.IsNullOrEmpty(token)) {
                    m_currentIndex++;
                    if (!IgnoreEmptyOptions) { throw new ParseException("Encountered null or empty argument!"); }

                    // An empty string is a legitimate operand wherever operands are reported in order.
                    if (token is not null && (StopParsingOptions || MustReturnChar1())) {
                        outOptArg = token;
                        return NonOptChar;
                    }

                    continue;
                }

                // Once parsing has stopped, everything is returned verbatim; this includes any further double dashes.
                if (StopParsingOptions) {
                    outOptArg = token;
                    m_currentIndex++;
                    return NonOptChar;
                }

                if (DoubleDashStopsParsing && token.Equals(DoubleDash, StringComparison.Ordinal)) {
                    m_currentIndex++;
                    BeginOperands(CurrentIndex - 1);
                    continue;
                }

                // Parameter files aren't passed back to the application.
                if (IsParamFileArg(token, out var paramFile) && paramFile is not null) {
                    try {
                        ReadParamFile(new FileInfo(paramFile));
                    } finally {
                        m_currentIndex++; // a caller continuing after an error must not read the same file again
                    }
                    continue;
                }

                break;
            }

            if (IsLongOption(AppArgs[m_currentIndex]) && !OnlyShortOpts) {
                return ActiveOptions.Length == 0 ? throw new ParseException("Cannot parse long option! No option list provided!") : ParseLongOption(out outOptArg);
            } else if (IsShortOption(AppArgs[CurrentIndex])) {
                // check if both arg lists are empty
                if (string.IsNullOrEmpty(ActiveShortOpts) && ActiveOptions.Length == 0) { throw new ParseException("Cannot parse short option! No option list provided!"); }
                return ParseShortOption(out outOptArg);
            }

            if (SelectedCommand is null && Commands.Length > 0) {
                return ParseMainCommand(out outOptArg);
            }

            var currentArg = AppArgs[CurrentIndex];
            var isOptionLike = currentArg.Length > 1 &&
                               (currentArg[0] == SingleDash ||
                                AllowWindowsConventions && currentArg[0] == SingleSlash);
            if (!IgnoreInvalidOptions && isOptionLike) {
                throw new ParseException(AppArgs[CurrentIndex], "Unexpected option argument!");
            }

            if (!isOptionLike && MustStopParsing()) {
                BeginOperands(CurrentIndex);
                return GetNextOpt(out outOptArg);
            }

            outOptArg = currentArg;
            m_currentIndex++;

            return MustReturnChar1() ? NonOptChar : InvalidOptChar;
        }

        /// <summary>
        /// Treats the input from the current index onwards as operands.
        /// </summary>
        /// <remarks>
        /// Parameter files are appended to the input, so their options may still follow.
        /// In that case the operands are held back until those options have been parsed.
        /// </remarks>
        /// <param name="stoppingIndex">Index of the double dash or operand which ended option parsing.</param>
        private void BeginOperands(int stoppingIndex) {
            var regionIndex = m_paramFileRegions.FindIndex(region => region.Start > stoppingIndex);
            var args = m_appArgs.ToList();
            if (regionIndex == -1) {
                args.InsertRange(CurrentIndex, m_deferredOperands);
                m_deferredOperands.Clear();
                StopParsingOptions = true;
            } else {
                var count = m_paramFileRegions[regionIndex].Start - CurrentIndex;
                m_deferredOperands.AddRange(args.GetRange(CurrentIndex, count));
                args.RemoveRange(CurrentIndex, count);
                for (var i = regionIndex; i < m_paramFileRegions.Count; i++) { m_paramFileRegions[i].Start -= count; }
            }

            m_appArgs = args.ToArray();
        }

        /// <summary>
        /// Consumes a bare command and continues parsing within its option scope.
        /// </summary>
        /// <param name="optArg">The next option argument, or the unknown command name when errors are ignored.</param>
        /// <returns>The next parser result after command selection, or the invalid-option sentinel for an ignored unknown command.</returns>
        /// <remarks>
        /// A command has no separate return code. SelectedCommand is updated even when the command is the last input token.
        /// </remarks>
        /// <exception cref="CommandMisspeltException">Strict matching fails and plausible command suggestions exist.</exception>
        /// <exception cref="CommandNotFoundException">Strict matching fails without plausible command suggestions.</exception>
        private int ParseMainCommand(out string? optArg) {
            var commandName = AppArgs[CurrentIndex];
            var command = Array.Find(Commands, item => item.Name.Equals(commandName, NameComparison));

            if (command is not null) {
                SelectedCommand = command;
                m_currentIndex++;
                ResetOptPosition();
                return GetNextOpt(out optArg);
            }

            var suggestions = FindCommandSuggestions(commandName);
            if (!IgnoreInvalidOptions) {
                if (suggestions.Length > 0) {
                    throw new CommandMisspeltException(commandName, suggestions);
                }

                throw new CommandNotFoundException(commandName);
            }

            optArg = commandName;
            m_currentIndex++;
            return InvalidOptChar;
        }

        /// <summary>
        /// Finds equally close command names within the accepted spelling-distance threshold.
        /// </summary>
        /// <param name="commandName">The command spelling entered by the user.</param>
        /// <returns>Closest acceptable names in declaration order, or an empty array.</returns>
        /// <remarks>
        /// Names are normalized with invariant uppercase for suggestions, independently of exact command-matching case settings.
        /// </remarks>
        private string[] FindCommandSuggestions(string commandName) {
            if (Commands.Length == 0) { return Array.Empty<string>(); }

            var normalizedCommand = commandName.ToUpperInvariant();
            var candidates = Commands
                .Select((command, index) => new {
                    command.Name,
                    Index = index,
                    Distance = DamerauLevenshteinDistance(normalizedCommand, command.Name.ToUpperInvariant())
                })
                .ToArray();
            var minimumDistance = candidates.Min(candidate => candidate.Distance);

            return candidates
                .Where(candidate => candidate.Distance == minimumDistance && candidate.Distance <= SuggestionThreshold(commandName.Length, candidate.Name.Length))
                .OrderBy(candidate => candidate.Index)
                .Select(candidate => candidate.Name)
                .ToArray();
        }

        /// <summary>
        /// Selects the maximum edit distance considered plausible for a command spelling.
        /// </summary>
        /// <param name="inputLength">Length of the entered command.</param>
        /// <param name="candidateLength">Length of a declared command.</param>
        /// <returns>One for lengths through four, two through eight, and three for longer names, using the larger length.</returns>
        private static int SuggestionThreshold(int inputLength, int candidateLength) {
            var length = Math.Max(inputLength, candidateLength);

            return length switch {
                <= 4 => 1,
                <= 8 => 2,
                _ => 3
            };
        }

        /// <summary>
        /// Computes an edit distance allowing insertion, deletion, substitution and adjacent transposition.
        /// </summary>
        /// <param name="source">The normalized input spelling.</param>
        /// <param name="target">The normalized declared spelling.</param>
        /// <returns>The restricted Damerau-Levenshtein, or optimal string alignment, distance between the strings.</returns>
        private static int DamerauLevenshteinDistance(string source, string target) {
            var distances = new int[source.Length + 1, target.Length + 1];
            for (var i = 0; i <= source.Length; i++) { distances[i, 0] = i; }
            for (var j = 0; j <= target.Length; j++) { distances[0, j] = j; }

            for (var i = 1; i <= source.Length; i++) {
                for (var j = 1; j <= target.Length; j++) {
                    var cost = source[i - 1] == target[j - 1] ? 0 : 1;
                    distances[i, j] = Math.Min(
                        Math.Min(distances[i - 1, j] + 1, distances[i, j - 1] + 1),
                        distances[i - 1, j - 1] + cost
                    );

                    if (i > 1 && j > 1 && source[i - 1] == target[j - 2] && source[i - 2] == target[j - 1]) {
                        distances[i, j] = Math.Min(distances[i, j], distances[i - 2, j - 2] + cost);
                    }
                }
            }

            return distances[source.Length, target.Length];
        }

        /// <summary>
        /// Gets the next option in the list, returning an object containing more detailled information about the option.
        /// </summary>
        /// <returns>An instance of <see cref="CommandOption"/> containing more detailled information about the option and argument (if applicable).</returns>
        /// <remarks>
        /// Tries boolean, double, float and integer conversion in that order, using the current culture, then retains the raw string.
        /// For the integer option identifier, use the out-argument overload; the current CommandOption constructor does not store that identifier.
        /// </remarks>
        public CommandOption GetNextOpt() {
            var optChar = GetNextOpt(out var optArg);

            if (optArg is null) {
                return new CommandOption(optChar);
            }

            if (bool.TryParse(optArg, out var outBool)) {
                return new CommandOption(optChar, outBool);
            } else if (double.TryParse(optArg, out var outDouble)) {
                return new CommandOption(optChar, outDouble);
            } else if (float.TryParse(optArg, out var outFloat)) {
                return new CommandOption(optChar, outFloat);
            } else if (int.TryParse(optArg, out var outInt)) {
                return new CommandOption(optChar, outInt);
            }

            return new CommandOption(optChar, optArg);
        }

        /// <summary>
        /// Parses long options
        /// </summary>
        /// <param name="optArg">Out var; the option's argument (if applicable)</param>
        /// <returns>
        /// If the option was found and no (ignored) errors were detected, the <see cref="Option.Value"/> of the argument.
        /// If an invalid option was found, '!' is returned.
        /// If a required argument is missing, '?' is returned.
        /// </returns>
        /// <exception cref="ParseException">If ignoring of errors is disabled and a parsing error occurs.</exception>
        protected int ParseLongOption(out string? optArg) {
            if (HasArgumentInOption(out var optName, out optArg)) {
                AppArgs[m_currentIndex] = optName;
            }

            AppArgs[m_currentIndex] = StripDashes(true);

            var nullableOpt = ActiveOptions.FindOptionOrDefault(AppArgs[m_currentIndex], NameComparison);
            if (nullableOpt is null) {
                var invalidOption = AppArgs[m_currentIndex];
                ++m_currentIndex;
                if (!IgnoreInvalidOptions) {
                    throw new ParseException(invalidOption, "Invalid option found!");
                }

                optArg = invalidOption;
                return InvalidOptChar;
            }

            var opt = (Option)nullableOpt;
            switch (opt.ArgumentType) {
                case ArgumentType.Required:
                    if (optArg == null && (CurrentIndex + 1 >= AppArgs.Length || IsLongOption(AppArgs[CurrentIndex + 1]) || IsShortOption(AppArgs[CurrentIndex + 1]))) {
                        ++m_currentIndex;
                        if (!IgnoreMissingArgument) {
                            throw new ParseException(AppArgs[CurrentIndex - 1], "Missing required argument!", true);
                        }

                        optArg = AppArgs[CurrentIndex - 1];
                        return MissingArgChar;

                    }

                    if (optArg != null) { break; }

                    optArg = AppArgs[CurrentIndex + 1];
                    ++m_currentIndex;
                    break;
                case ArgumentType.Optional:
                    // DRY this off at some point
                    if (optArg == null && CurrentIndex + 1 < AppArgs.Length && !IsLongOption(AppArgs[CurrentIndex + 1]) && !IsShortOption(AppArgs[CurrentIndex + 1])) {
                        optArg = AppArgs[CurrentIndex + 1];
                        ++m_currentIndex;
                    }
                    break;
            }

            ++m_currentIndex;
            return opt.Value;
        }

        /// <summary>
        /// Attempts to retrieve the argument for the current short option.
        ///
        /// This is only a helper method to keep the code cleaner.
        /// </summary>
        /// <param name="arg">A reference to the current optArg parameter in <see cref="ParseShortOption(out string?)"/></param>
        /// <param name="incrementCurrentIndex" >Whether or not to increment <see cref="m_currentIndex"/></param>
        /// <returns><code>true</code> if an argument was found for the current option. <code>false</code> otherwise.</returns>
        protected bool TryGetArgumentForShortOption(ref string? arg, out bool incrementCurrentIndex) {
            incrementCurrentIndex = false; // pre-set this

            if (m_optPosition + 1 < AppArgs[CurrentIndex].Length) {
                arg = AppArgs[CurrentIndex].Substring(m_optPosition + 1);
                return true;
            }

            if (CurrentIndex + 1 >= AppArgs.Length) {
                return false;
            }

            if (IsLongOption(AppArgs[CurrentIndex + 1]) || IsShortOption(AppArgs[CurrentIndex + 1])) {
                return false;
            }

            arg = AppArgs[CurrentIndex + 1];
            incrementCurrentIndex = true;

            return true;
        }

        /// <summary>
        /// Parses a single short option.
        /// </summary>
        /// <param name="optArg">Out var; the argument required for the option.</param>
        /// <returns>The current option value.</returns>
        /// <exception cref="ParseException">If ignoring of errors is disabled (default) will throw a ParseException if an error occurs.</exception>
        protected int ParseShortOption(out string? optArg) {
            optArg = null;
            var curOpt = AppArgs[CurrentIndex][m_optPosition];

            var argType = ShortOptRequiresArg(curOpt);
            switch (argType) {
                case null:
                    ResetOptPosition();
                    m_currentIndex++;
                    return InvalidOptChar;
                case ArgumentType type: {
                    bool incrementCurrentIndex;

                    switch (type) {
                        default:
                            if (AppArgs[CurrentIndex].Length > m_optPosition + 1) {
                                m_optPosition++;
                                return curOpt;
                            }
                            break;
                        case ArgumentType.Optional:
                            TryGetArgumentForShortOption(ref optArg, out incrementCurrentIndex);
                            if (incrementCurrentIndex) { m_currentIndex++; }
                            break;
                        case ArgumentType.Required:
                            if (!TryGetArgumentForShortOption(ref optArg, out incrementCurrentIndex)) {
                                // Consume the option, otherwise the next call would report it again.
                                ResetOptPosition();
                                m_currentIndex++;
                                return IgnoreMissingArgument ? MissingArgChar : throw new ParseException(curOpt.ToString(), "Missing argument for option!", true);
                            }
                            if (incrementCurrentIndex) { m_currentIndex++; }
                            break;
                    }

                    break;
                }
            }

            ResetOptPosition();
            m_currentIndex++;

            return curOpt;
        }

        /// <summary>
        /// Gets a value indicating whether or not a short option requires an argument.
        /// </summary>
        /// <param name="shortOpt">The opt to check for.</param>
        /// <returns>The declared argument mode, or null for an ignored unknown short option.</returns>
        /// <exception cref="ParseException">If ignoring errors is disabled (default) and an error occurs during parsing.</exception>
        protected ArgumentType? ShortOptRequiresArg(char shortOpt) {
            if (ActiveShortOpts is not null && !string.IsNullOrEmpty(ActiveShortOpts)) {
                // The mode prefix and argument markers are syntax, not declared options.
                var firstOption = ActiveShortOpts[0] == '+' || ActiveShortOpts[0] == '-' ? 1 : 0;
                var posInStr = shortOpt == ':' || shortOpt == ';' ? -1 : ActiveShortOpts.IndexOf(shortOpt, firstOption);
                if (posInStr == -1) {
                    goto CheckLongOpt;
                }

                try {

                    char charToCheck;
                    if (posInStr < ActiveShortOpts.Length - 1) {
                        charToCheck = ActiveShortOpts[posInStr + 1];
                    } else {
                        charToCheck = ActiveShortOpts[posInStr];
                    }

                    switch (charToCheck) {
                        case ':':
                            return ArgumentType.Required;
                        case ';':
                            return ArgumentType.Optional;
                        default:
                            return ArgumentType.None;
                    }
                } catch {
                    goto CheckLongOpt;
                }
            }

        CheckLongOpt:
            if (ActiveOptions.Length == 0) {
                return IgnoreInvalidOptions ? null : throw new ParseException(shortOpt.ToString(), "Invalid option list!");
            }
            var nullableOpt = ActiveOptions.FindOptionOrDefault(shortOpt);

            if (nullableOpt == null) {
                return IgnoreInvalidOptions ? null : throw new ParseException(shortOpt.ToString(), "Encountered unknown option!");
            }

            var opt = (Option)nullableOpt;
            return opt.ArgumentType ?? ArgumentType.None;
        }

        /// <summary>
        /// Determines whether or not the current option contains its argument with the string or not.
        /// </summary>
        /// <param name="optName">Out var; the name of the option</param>
        /// <param name="argVal">Out var; the value of the argument</param>
        /// <returns><code >true</code> if the option contains its argument. <code >false</code> otherwise.</returns>
        protected bool HasArgumentInOption(out string optName, out string? argVal) {
            var curArg = AppArgs[CurrentIndex];

            // Only the first separator is syntax; any later ones belong to the value, e.g. --url=C:\path or /url:key=value
            var separator = ArgumentSplitter().Match(curArg);
            var separatorIndex = separator.Success ? separator.Index : -1;
            if (AllowWindowsConventions) {
                var windowsIndex = curArg.IndexOf(WinArgSeparator);
                if (windowsIndex != -1 && (separatorIndex == -1 || windowsIndex < separatorIndex)) { separatorIndex = windowsIndex; }
            }

            if (separatorIndex == -1) {
                optName = StripDashes(true); // we can set this to true, because this method will only ever be called for long opts
                argVal = null;
                return false;
            }

            optName = curArg.Substring(0, separatorIndex);
            argVal = curArg.Substring(separatorIndex + 1);
            return true;
        }

        /// <summary>
        /// Strips leading dashes from strings.
        /// </summary>
        /// <remarks >
        /// If <see cref="AllowWindowsConventions" /> is enabled, then this method will also strip leading slashes!
        /// </remarks>
        /// <param name="isLongOpt">Whether or not the current option is a long option.</param>
        /// <returns>The stripped string</returns>
        protected string StripDashes(bool isLongOpt) {
            var curArg = AppArgs[m_currentIndex];

            if (AllowWindowsConventions &&
                curArg.StartsWith(SingleSlash.ToString())) {
                return curArg.Substring(1);
            }

            if (!curArg.StartsWith(DoubleDash) &&
                !curArg.StartsWith(SingleDash.ToString())) {
                return curArg;
            }

            if (isLongOpt && curArg.StartsWith(DoubleDash)) {
                return curArg.Substring(2);
            } else if (curArg.StartsWith(SingleDash.ToString())) {
                return curArg.Substring(1);
            }

            return curArg;
        }

        /// <summary>
        /// Gets a value indicating whether or not the parser shall stop here.
        /// </summary>
        /// <param name="arg">The arg to check</param>
        /// <returns><code>true</code> if the parser shall stop parsing. <code >false</code> otherwise.</returns>
        protected static bool ShallStopParsing(ref string arg) {
            return !string.IsNullOrEmpty(arg) &&
                   arg.Equals("--", StringComparison.CurrentCultureIgnoreCase);
        }

        /// <summary>
        /// Gets a value indicating whether or not the current string is a long option.
        /// </summary>
        /// <param name="arg">The string to check.</param>
        /// <returns><code >true</code> if the passed string is a long option.</returns>
        protected bool IsLongOption(string arg) {
            if (string.IsNullOrEmpty(arg)) { return false; }

            if (
                arg.Length >= 3 &&
                arg[0] == SingleDash &&
                arg[1] == SingleDash
            ) { return true; }

            // Check for Windows- or Powershell-style arguments.
            // Extra checks are needed, as they would theoretically interfere with short opts,
            // so a check to determine whether or not the option is found in Options is required.
            if (
                AllowWindowsConventions     &&
                arg.Length >= 2             &&
                arg[0] == SingleSlash       ||
                AllowPowershellConventions  &&
                arg.Length >= 2             &&
                arg[0] == SingleDash
                // This parsing method is really similar to Windows option parsing..
            ) {
                // Need to check without the option argument and the first character.
                if (ActiveOptions.Length == 0) { return false; }
                var index = arg.IndexOfAny(new [] { WinArgSeparator, GnuArgSeparator, ' ' });
                if (index >= 1) {
                    arg = arg.Substring(1, index - 1);
                } else if (arg.Length >= 1) {
                    arg = arg.Substring(1);
                }
                return ActiveOptions.Any(o => o.Name?.Equals(arg, NameComparison) == true);
            }

            return false;
        }

        /// <summary>
        /// Gets a value indicating whether or not the current string is/contains a (or more) short option
        /// </summary>
        /// <param name="arg">The string to check.</param>
        /// <returns><code >true</code> if the string contains one or more short options</returns>
        protected bool IsShortOption(string arg) {
            if (string.IsNullOrEmpty(arg)) { return false; }

            if (
                AllowWindowsConventions &&
                arg.Length > 1          &&
                arg[0] == SingleSlash   &&
                arg[1] != SingleSlash
            ) { return true; }

            return arg.Length > 1       &&
                   arg[0] == SingleDash &&
                   arg[1] != SingleDash;
        }

        /// <summary>
        /// Gets a value indicating whether or not a given option is a paramfile option.
        /// <see cref="AllowParamFiles"/>.
        /// </summary>
        /// <remarks >
        /// If <paramref name="arg"/> is a valid paramfile option, but the file doesn't exist, <paramref name="paramFile"/> will be set to <code>null</code>.
        /// Otherwise, <paramref name="paramFile"/> will be set to the path to the file.
        /// </remarks>
        /// <param name="arg">The argument to check.</param>
        /// <param name="paramFile">An out param containing either null or the path to the file.</param>
        /// <returns>True for parameter-file syntax when enabled, even if the file is missing; false otherwise.</returns>
        protected bool IsParamFileArg(string arg, out string? paramFile) {
            paramFile = null; // pre-set this so we don't have to do it everywhere
            if (string.IsNullOrEmpty(arg) || !AllowParamFiles || arg.Length < 2) { return false; }

            if (arg[0] != SingleAtSymbol) { return false; }

            arg = arg.TrimStart('@');

            if (File.Exists(arg)) {
                paramFile = arg;
            }

            return true;
        }

        /// <summary>
        /// Reads the incoming param file and adds the contents to <see cref="AppArgs"/>
        /// </summary>
        /// <param name="paramFile">The file to read.</param>
        /// <remarks>
        /// File lines are appended after the original input rather than inserted at the reference token.
        /// Empty and comment lines are skipped. File I/O exceptions propagate to the caller.
        /// </remarks>
        /// <exception cref="ParseException">The file references itself, directly or indirectly, or an expansion limit is exceeded.</exception>
        protected void ReadParamFile(FileInfo paramFile) {
            if (paramFile is null || !paramFile.Exists) { return; }

            var path = paramFile.FullName;
            var parent = m_paramFileRegions.LastOrDefault(region => region.Start <= CurrentIndex);

            for (var ancestor = parent; ancestor is not null; ancestor = ancestor.Parent) {
                if (ancestor.Path == path) { throw ParseException.ForParamFile(path, "Parameter file references itself!"); }
            }

            if (++m_paramFileCount > MaxParamFiles) {
                throw ParseException.ForParamFile(path, $"More than {MaxParamFiles} parameter files were referenced!");
            }

            var lines = ReadParamFileLines(path);
            if (lines.Count == 0) { return; }

            m_paramFileRegions.Add(new ParamFileRegion(AppArgs.Length, path, parent));
            m_appArgs = m_appArgs.Concat(lines).ToArray();
        }

        /// <summary>
        /// Reads the arguments from a parameter file without exceeding the remaining character allowance.
        /// </summary>
        /// <param name="path">The file to read.</param>
        /// <returns>All lines which are neither empty nor comments.</returns>
        /// <remarks>The length is checked while reading, because devices and growing files don't report a usable size.</remarks>
        private List<string> ReadParamFileLines(string path) {
            var contents = new StringBuilder();
            using (var reader = new StreamReader(path)) {
                var buffer = new char[4096];
                int count;
                while ((count = reader.Read(buffer, 0, buffer.Length)) > 0) {
                    m_paramFileCharacters += count;
                    if (m_paramFileCharacters > MaxParamFileCharacters) {
                        throw ParseException.ForParamFile(path, $"Parameter files exceed {MaxParamFileCharacters} characters!");
                    }

                    contents.Append(buffer, 0, count);
                }
            }

            var lines = new List<string>();
            using (var reader = new StringReader(contents.ToString())) {
                while (reader.ReadLine() is { } line) {
                    var trimmed = line.Trim();
                    if (trimmed.Length > 0 && trimmed[0] != '#') { lines.Add(line); }
                }
            }

            return lines;
        }

        /// <summary>
        /// Records where a parameter file's arguments begin and which file referenced it.
        /// </summary>
        private sealed class ParamFileRegion {

            /// <summary>
            /// Records a region appended to the input buffer.
            /// </summary>
            /// <param name="start">Index of the region's first argument.</param>
            /// <param name="path">Full path of the file which supplied the arguments.</param>
            /// <param name="parent">Region containing the reference to this file, or null if it was referenced on the command line.</param>
            internal ParamFileRegion(int start, string path, ParamFileRegion? parent) {
                Start = start;
                Path = path;
                Parent = parent;
            }

            /// <summary>
            /// Gets or sets the index of the first argument. Moves down when operands before the region are held back.
            /// </summary>
            internal int Start { get; set; }

            /// <summary>
            /// Gets the full path, which is compared with referenced files to detect cycles.
            /// </summary>
            internal string Path { get; }

            /// <summary>
            /// Gets the region which referenced this file, or null for the command line. Following parents yields all files being expanded.
            /// </summary>
            internal ParamFileRegion? Parent { get; }

        }
    }

}
