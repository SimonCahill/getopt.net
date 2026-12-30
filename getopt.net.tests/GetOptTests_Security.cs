using getopt.net.Typed;

namespace getopt.net.tests {

    /// <summary>
    /// Guards against input which silently drops arguments, crashes the parser or prevents it from finishing.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class GetOptTests_Security {

        /// <summary>
        /// Holds the parameter files written by the current test.
        /// </summary>
        private string m_directory = string.Empty;
        /// <summary>
        /// Retains the process-wide POSIXLY_CORRECT value so that it can be restored.
        /// </summary>
        private string? m_posixlyCorrect;

        /// <summary>
        /// Creates an empty directory and clears POSIXLY_CORRECT, so the host environment cannot affect results.
        /// </summary>
        [TestInitialize]
        public void Initialize() {
            m_directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(m_directory);
            m_posixlyCorrect = Environment.GetEnvironmentVariable("POSIXLY_CORRECT");
            Environment.SetEnvironmentVariable("POSIXLY_CORRECT", null);
        }

        /// <summary>
        /// Restores POSIXLY_CORRECT and deletes the parameter files.
        /// </summary>
        [TestCleanup]
        public void Cleanup() {
            Environment.SetEnvironmentVariable("POSIXLY_CORRECT", m_posixlyCorrect);
            Directory.Delete(m_directory, true);
        }

        /// <summary>
        /// Checks that input after an empty argument is parsed, and that empty operands are only returned in in-order or stopped parsing.
        /// </summary>
        [TestMethod]
        public void EmptyArgumentDoesNotEndParsing() {
            Assert.AreEqual("n", Drain(Legacy("", "--dry-run")));
            Assert.AreEqual("1= n", Drain(Legacy("-", "", "--dry-run")));
            Assert.AreEqual("1= 1=-n", Drain(Legacy("", "--", "", "-n")));

            var result = Typed().Parse(new[] { "file", "", "--dry-run" });
            Assert.IsTrue(result.DryRun);
            CollectionAssert.AreEqual(new[] { "file", "" }, result.Rest);
        }

        /// <summary>
        /// Checks that strict handling rejects an empty argument but lets the caller continue after it.
        /// </summary>
        [TestMethod]
        public void EmptyArgumentStillThrowsWhenNotIgnored() {
            var getopt = Legacy("", "", "-n");
            getopt.IgnoreEmptyOptions = false;

            Assert.ThrowsException<ParseException>(() => getopt.GetNextOpt(out _));
            Assert.AreEqual('n', getopt.GetNextOpt(out _));
        }

        /// <summary>
        /// Checks that options following blank and comment lines in a parameter file are parsed.
        /// </summary>
        [TestMethod]
        public void BlankAndCommentLinesDoNotEndParsing() {
            var path = Write("args", "# comment", "", "-v", "   ", "--dry-run");

            var result = Typed().Parse(new[] { "@" + path });
            Assert.AreEqual(1, result.Verbose.Length);
            Assert.IsTrue(result.DryRun);
        }

        /// <summary>
        /// Checks that direct and indirect self-references are reported instead of exhausting the stack or memory.
        /// </summary>
        [TestMethod]
        [Timeout(30000)]
        public void CyclicParameterFilesAreRejected() {
            var direct = Write("direct", "-v", "@" + PathTo("direct"));
            var first = Write("first", "@" + PathTo("second"));
            Write("second", "-v", "@" + first);

            foreach (var path in new[] { direct, first }) {
                Assert.IsFalse(Typed().TryParse(new[] { "@" + path }, out var options, out var error));
                Assert.IsNull(options);
                Assert.AreEqual(ParseErrorKind.InvalidParameterFile, error!.Kind);
            }
        }

        /// <summary>
        /// Checks that acyclic files cannot trigger exponential expansion.
        /// </summary>
        [TestMethod]
        [Timeout(30000)]
        public void ParameterFileFanOutIsLimited() {
            // 2^20 expansions without a cycle
            for (var i = 0; i < 20; i++) { Write($"f{i}", "@" + PathTo($"f{i + 1}"), "@" + PathTo($"f{i + 1}")); }
            Write("f20", "-v");

            Assert.IsFalse(Typed().TryParse(new[] { "@" + PathTo("f0") }, out _, out var error));
            Assert.AreEqual(ParseErrorKind.InvalidParameterFile, error!.Kind);
        }

        /// <summary>
        /// Checks that reading stops once the character limit is exceeded.
        /// </summary>
        [TestMethod]
        [Timeout(30000)]
        public void ParameterFileSizeIsLimited() {
            var path = Write("large", new string('x', 16 * 1024 * 1024 + 1));

            Assert.IsFalse(Typed().TryParse(new[] { "@" + path }, out _, out var error));
            Assert.AreEqual(ParseErrorKind.InvalidParameterFile, error!.Kind);
        }

        /// <summary>
        /// Guards against cycle detection rejecting a file which is merely referenced more than once.
        /// </summary>
        [TestMethod]
        public void RepeatedAndNestedParameterFilesAreAccepted() {
            var inner = Write("inner", "-v");
            var outer = Write("outer", "@" + inner, "@" + inner);

            Assert.AreEqual(3, Typed().Parse(new[] { "@" + outer, "@" + inner }).Verbose.Length);
        }

        /// <summary>
        /// Checks that a flag repeated within one group is returned each time without reading past the argument.
        /// </summary>
        [TestMethod]
        public void RepeatedShortFlagsAreAllReturned() {
            Assert.AreEqual("v v n v", Drain(Legacy("", "-vvnv")));
            Assert.AreEqual("v f=v", Drain(Legacy("", "-vfv")));
            Assert.AreEqual(3, Typed().Parse(new[] { "-vvv" }).Verbose.Length);
        }

        /// <summary>
        /// Checks that mode prefixes and argument markers in the short-option specification cannot be passed as options.
        /// </summary>
        /// <param name="argument">An argument containing a specification character instead of a declared option.</param>
        [DataTestMethod]
        [DataRow("-v-")]
        [DataRow("-:")]
        [DataRow("-;")]
        [DataRow("-v:")]
        [DataRow("-+")]
        public void ShortOptionSyntaxIsNotAnOption(string argument) {
            Assert.IsFalse(Typed().TryParse(new[] { argument }, out _, out var error));
            Assert.AreEqual(ParseErrorKind.UnknownOption, error!.Kind);

            var getopt = Legacy("+", argument);
            getopt.IgnoreInvalidOptions = false;
            Assert.ThrowsException<ParseException>(() => Drain(getopt));
        }

        /// <summary>
        /// Checks that a short option missing its value is consumed, whether the error is ignored or thrown.
        /// </summary>
        [TestMethod]
        public void MissingShortArgumentIsConsumed() {
            var getopt = Legacy("", "-vf");
            getopt.IgnoreMissingArgument = true;
            Assert.AreEqual("v ?", Drain(getopt));

            getopt = Legacy("", "-f", "-n");
            getopt.IgnoreMissingArgument = true;
            Assert.AreEqual("? n", Drain(getopt));

            var strict = Legacy("", "-f", "-n");
            Assert.ThrowsException<ParseException>(() => strict.GetNextOpt(out _));
            Assert.AreEqual("n", Drain(strict));
        }

        /// <summary>
        /// Checks that double dashes after the first are returned as operands.
        /// </summary>
        [TestMethod]
        public void OnlyFirstDoubleDashIsConsumed() {
            Assert.AreEqual("1=-- 1=x 1=--", Drain(Legacy("", "--", "--", "x", "--")));
        }

        /// <summary>
        /// Checks that options from files referenced before a double dash are parsed, and operands keep their order.
        /// </summary>
        [TestMethod]
        public void DoubleDashDoesNotDisableParameterFileOptions() {
            var second = Write("second", "-v", "--", "-c");
            var first = Write("first", "--dry-run", "@" + second, "--", "-b");

            Assert.AreEqual("n v 1=-a 1=-b 1=-c", Drain(Legacy("", "@" + first, "--", "-a")));
            Assert.AreEqual("f=-- n", Drain(Legacy("", "@" + Write("dry", "--dry-run"), "-f", "--")));
            Assert.AreEqual("1=@" + first, Drain(Legacy("", "--", "@" + first)));
        }

        /// <summary>
        /// Checks that POSIX mode parses options up to the first operand and returns everything after it.
        /// </summary>
        /// <param name="useEnvironment">Whether to enable the mode through POSIXLY_CORRECT instead of a plus prefix.</param>
        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void PosixModeRetainsAllArguments(bool useEnvironment) {
            if (useEnvironment) { Environment.SetEnvironmentVariable("POSIXLY_CORRECT", "1"); }
            var prefix = useEnvironment ? "" : "+";

            Assert.AreEqual("f=x n", Drain(Legacy(prefix, "-f", "x", "--dry-run")));
            Assert.AreEqual("f=x n 1=op 1=-v 1=--", Drain(Legacy(prefix, "--file", "x", "-n", "op", "-v", "--")));

            var path = Write("args", "op2", "-n");
            Assert.AreEqual("v 1=op1 1=op2 1=-n", Drain(Legacy(prefix, "@" + path, "-v", "op1")));
        }

        /// <summary>
        /// Checks that a minus prefix, which typed parsers always use, overrides POSIXLY_CORRECT.
        /// </summary>
        [TestMethod]
        public void InOrderPrefixTakesPrecedenceOverPosixEnvironment() {
            Environment.SetEnvironmentVariable("POSIXLY_CORRECT", "1");

            Assert.AreEqual("1=op n", Drain(Legacy("-", "op", "-n")));
            Assert.IsTrue(Typed().Parse(new[] { "--file", "x", "op", "--dry-run" }).DryRun);
        }

        /// <summary>
        /// Checks that only the first separator is removed when Windows conventions are enabled.
        /// </summary>
        /// <param name="argument">A long option containing its value.</param>
        /// <param name="expected">The value which must be returned unchanged.</param>
        [DataTestMethod]
        [DataRow(@"--file=C:\a", @"C:\a")]
        [DataRow("--file=https://host:80/x?a=b", "https://host:80/x?a=b")]
        [DataRow(@"--file C:\a", @"C:\a")]
        [DataRow(@"/file:C:\a", @"C:\a")]
        [DataRow(@"/file=C:\a", @"C:\a")]
        [DataRow("/file:key=value", "key=value")]
        [DataRow("/file:", "")]
        [DataRow("--file==:", "=:")]
        public void WindowsSeparatorsInsideValuesArePreserved(string argument, string expected) {
            var getopt = Legacy("", argument);
            getopt.AllowWindowsConventions = true;
            Assert.AreEqual($"f={expected}", Drain(getopt));
        }

        /// <summary>
        /// Checks that colons remain ordinary characters when Windows conventions are disabled.
        /// </summary>
        [TestMethod]
        public void ColonIsNotASeparatorWithoutWindowsConventions() {
            Assert.AreEqual(@"f=C:\a", Drain(Legacy("", @"--file=C:\a")));
            Assert.AreEqual("!=file:x", Drain(Legacy("", "--file:x")));
        }

        /// <summary>
        /// Creates a legacy parser which declares file, verbose and dry-run options.
        /// </summary>
        /// <param name="prefix">The mode prefix for the short-option specification, or an empty string.</param>
        /// <param name="args">The command-line arguments.</param>
        /// <returns>A parser which accepts parameter files.</returns>
        private static GetOpt Legacy(string prefix, params string[] args) {
            return new GetOpt(args, prefix + "f:vn",
                new Option("file", ArgumentType.Required, 'f'),
                new Option("verbose", ArgumentType.None, 'v'),
                new Option("dry-run", ArgumentType.None, 'n')
            ) { AllowParamFiles = true };
        }

        /// <summary>
        /// Creates a typed parser with the same options as the legacy parser, plus operand capture.
        /// </summary>
        /// <returns>A parser which accepts parameter files.</returns>
        private static Parser<Model> Typed() {
            return new ParserBuilder<Model>(new ParserSettings { AllowParamFiles = true })
                .AddOption(model => model.File, "file", 'f')
                .AddOption(model => model.Verbose, "verbose", 'v', argumentType: ArgumentType.None)
                .AddFlag(model => model.DryRun, "dry-run", 'n')
                .AddArguments(model => model.Rest)
                .Build();
        }

        /// <summary>
        /// Lists every result, failing instead of hanging if the parser stops making progress.
        /// </summary>
        /// <param name="getopt">The parser to exhaust.</param>
        /// <returns>Space-separated results as option or option=value, with 1 denoting an operand.</returns>
        private static string Drain(GetOpt getopt) {
            var results = new List<string>();
            int option;
            while ((option = getopt.GetNextOpt(out var argument)) != -1) {
                var name = option == GetOpt.NonOptChar ? "1" : ((char)option).ToString();
                results.Add(argument is null ? name : $"{name}={argument}");
                Assert.IsTrue(results.Count < 100, "The parser made no progress.");
            }

            return string.Join(" ", results);
        }

        /// <summary>
        /// Gets the path of a parameter file, which need not exist yet.
        /// </summary>
        /// <param name="name">The file name.</param>
        /// <returns>A path within the current test's directory.</returns>
        private string PathTo(string name) => Path.Combine(m_directory, name);

        /// <summary>
        /// Writes a parameter file for the current test.
        /// </summary>
        /// <param name="name">The file name.</param>
        /// <param name="lines">The lines to write.</param>
        /// <returns>The path of the written file.</returns>
        private string Write(string name, params string[] lines) {
            File.WriteAllLines(PathTo(name), lines);

            return PathTo(name);
        }

        /// <summary>
        /// Receives the typed equivalents of the legacy options.
        /// </summary>
        public class Model {
            /// <summary>
            /// Gets or sets the value of the file option.
            /// </summary>
            public string? File { get; set; }

            /// <summary>
            /// Gets or sets one element per occurrence of the verbose flag.
            /// </summary>
            public bool[] Verbose { get; set; } = Array.Empty<bool>();

            /// <summary>
            /// Gets or sets whether the dry-run flag was supplied.
            /// </summary>
            public bool DryRun { get; set; }

            /// <summary>
            /// Gets or sets the operands in input order.
            /// </summary>
            public string[] Rest { get; set; } = Array.Empty<string>();
        }

    }

}
