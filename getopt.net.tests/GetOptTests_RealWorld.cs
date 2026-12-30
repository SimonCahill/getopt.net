using System;

namespace getopt.net.tests {

    [TestClass]
    public class GetOptTests_RealWorld {

        [TestMethod]
        public void TestGetNextOptLong() {
            var opt = new GetOpt {
                AppArgs = ["--help"],
                Options = [new Option { Name = "help", ArgumentType = ArgumentType.None, Value = 'h' }]
            };

            char optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('h', optChar);
            Assert.AreEqual(null, optArg);
        }

        [TestMethod]
        public void TestGetNextOptLongWithRequiredArg_SeperatedByEquals() {
            var opt = new GetOpt {
                AppArgs = ["--test=test"],
                Options = [new Option { Name = "test", ArgumentType = ArgumentType.Required, Value = 't' }]
            };

            char optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('t', optChar);
            Assert.AreEqual("test", optArg);
        }

        [TestMethod]
        public void TestGetNextOptLongWithRequiredArgs_SeparatedBySpace() {
            var opt = new GetOpt {
                AppArgs = ["--test test"],
                Options = [new Option { Name = "test", ArgumentType = ArgumentType.Required, Value = 't' }]
            };

            char optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('t', optChar);
            Assert.AreEqual("test", optArg);
        }

        [TestMethod]
        public void TestGetNextOptLongWithRequiredArgs_SeparatedByArg() {
            var opt = new GetOpt {
                AppArgs = ["--test", "test"],
                Options = [new Option { Name = "test", ArgumentType = ArgumentType.Required, Value = 't' }]
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('t', optChar);
            Assert.AreEqual("test", optArg);
        }

        [TestMethod]
        public void TestGetNextOptLongWithMultipleArgs() {
            var opt = new GetOpt {
                AppArgs = ["--test", "test", "--test2", "--test3=test3", "--test4 test4"],
                Options = [
                    new Option { Name = "test",     ArgumentType = ArgumentType.Required,   Value = 't' },
                    new Option { Name = "test2",    ArgumentType = ArgumentType.None,       Value = '1' },
                    new Option { Name = "test3",    ArgumentType = ArgumentType.Optional,   Value = '2' },
                    new Option { Name = "test4",    ArgumentType = ArgumentType.Required,   Value = '3' }
                ]
            };

            char optChar = (char)opt.GetNextOpt(out string? optArg);
            Assert.AreEqual('t', optChar);
            Assert.AreEqual("test", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('1', optChar);
            Assert.AreEqual(null, optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('2', optChar);
            Assert.AreEqual("test3", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('3', optChar);
            Assert.AreEqual("test4", optArg);
        }

        [TestMethod]
        public void TestGetNextOptShort_WithoutLongOpts() {
            var opt = new GetOpt {
                ShortOpts = "hc:vf;",
                AppArgs = ["-h", "-ctest", "-v", "-f", "-ftest", "-f", "test2"]
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('h', optChar);
            Assert.AreEqual(null, optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('c', optChar);
            Assert.AreEqual("test", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('v', optChar);
            Assert.AreEqual(null, optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('f', optChar);
            Assert.AreEqual(null, optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('f', optChar);
            Assert.AreEqual("test", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('f', optChar);
            Assert.AreEqual("test2", optArg);
        }

        [TestMethod]
        public void TestGetNextOptShort_EmptyOptionalAtEnd() {
            var opt = new GetOpt {
                ShortOpts = "hc:vf;F;g;",
                AppArgs = ["-h", "-ctest", "-v", "-ftest", "-F", "test2", "-g"]
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('h', optChar);
            Assert.AreEqual(null, optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('c', optChar);
            Assert.AreEqual("test", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('v', optChar);
            Assert.AreEqual(null, optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('f', optChar);
            Assert.AreEqual("test", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('F', optChar);
            Assert.AreEqual("test2", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('g', optChar);
            Assert.AreEqual(null, optArg);
        }

        [TestMethod]
        public void TestGetNextOptShortWithRequiredArgs_SeparatedBySpace() {
            var opt = new GetOpt {
                ShortOpts = "G:V:",
                AppArgs = ["-G", "debug", "-V", "test"]
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('G', optChar);
            Assert.AreEqual("debug", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('V', optChar);
            Assert.AreEqual("test", optArg);
        }

        [TestMethod]
        public void TestGetNextOptShort_WithFallbackToLongOpt() {
            var opt = new GetOpt {
                Options = [
                    new Option { Name = "help",     ArgumentType = ArgumentType.None,           Value = 'h' },
                    new Option { Name = "config",   ArgumentType = ArgumentType.Required,       Value = 'c' },
                    new Option { Name = "version",  ArgumentType = ArgumentType.None,           Value = 'v' }
                ],
                ShortOpts = "hv", // intentionally leaving out config to test fallbar to long opts
                AppArgs = ["-hv", "-ctest"]
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('h', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('v', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('c', optChar);
            Assert.AreEqual("test", optArg);
        }

        [TestMethod]
        public void TestGetNextOptShort_AllOptsInSameString() {
            var opt = new GetOpt {
                Options = [
                    new Option { Name = "help",     ArgumentType = ArgumentType.None,           Value = 'h' },
                    new Option { Name = "config",   ArgumentType = ArgumentType.Required,       Value = 'c' },
                    new Option { Name = "version",  ArgumentType = ArgumentType.None,           Value = 'v' }
                ],
                ShortOpts = "hvc:", // intentionally leaving out config to test fallbar to long opts
                AppArgs = ["-hvctest"]
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('h', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('v', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('c', optChar);
            Assert.AreEqual("test", optArg);
        }

        [TestMethod]
        public void TestGetNextOptShort_AllOptsInSameString_WithErrors_NoException() {
            var opt = new GetOpt {
                ShortOpts = "t",
                Options = [],
                AppArgs = ["-te"],
                IgnoreInvalidOptions = true
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('t', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual(GetOpt.InvalidOptChar, optChar);
            Assert.IsNull(optArg);
        }

        [TestMethod]
        public void TestGetNextOptShort_MultipleOptsAndArgs() {
            var opt = new GetOpt {
                Options = [
                    new Option { Name = "config",           ArgumentType = ArgumentType.Required,   Value = 'c' },
                    new Option { Name = "log-lvl",          ArgumentType = ArgumentType.Required,   Value = 'L' },
                    new Option { Name = "help",             ArgumentType = ArgumentType.None,       Value = 'h' },
                    new Option { Name = "version",          ArgumentType = ArgumentType.None,       Value = 'v' },
                    new Option { Name = "check-updates",    ArgumentType = ArgumentType.None,       Value = 'U' },
                    new Option { Name = "reset-cfg",        ArgumentType = ArgumentType.Optional,   Value = '%' }
                // add more as required
                ],
                ShortOpts = "c:L:hv%U",
                DoubleDashStopsParsing = true,
                AppArgs = ["-ctest.json", "-Ltrace"]
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('c', optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual("test.json", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('L', optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual("trace", optArg);
        }

        [TestMethod]
        public void TestFilenameOnly_DoNotIgnoreInvalidOpts() {
            var opt = new GetOpt {
                ShortOpts = string.Empty,
                Options = [],
                AppArgs = ["filename.txt"],
                IgnoreInvalidOptions = false
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual(GetOpt.InvalidOptChar, optChar);
            Assert.AreEqual("filename.txt", optArg);
        }

        [TestMethod]
        public void TestFilenameOnly_IgnoreInvalidOpts() {
            var opt = new GetOpt {
                ShortOpts = string.Empty,
                Options = [],
                AppArgs = ["filename.txt"]
            };
            string? optArg;
            Assert.AreEqual(GetOpt.InvalidOptChar, (char)opt.GetNextOpt(out optArg));
        }

        [TestMethod]
        public void TestFilenameWithPreceedingDashes() {
            var opt = new GetOpt {
                ShortOpts = string.Empty,
                Options = [],
                DoubleDashStopsParsing = true,
                AppArgs = ["--", "--filename.txt"]
            };
            Assert.AreEqual(1, opt.GetNextOpt(out var _));
        }

        [TestMethod]
        public void TestOptionBeforeFilename_DoNotIgnoreInvalidOpts() {
            var opt = new GetOpt {
                ShortOpts = "t",
                Options = [],
                AppArgs = ["-t", "filename.txt"],
                IgnoreInvalidOptions = false
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('t', optChar);
            Assert.IsNull(optArg);
            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual(GetOpt.InvalidOptChar, optChar);
            Assert.AreEqual("filename.txt", optArg);
        }

        [TestMethod]
        public void TestOptionBeforeFilename_IgnoreInvalidOpts() {
            var opt = new GetOpt {
                ShortOpts = "t",
                Options = [],
                AppArgs = ["-t", "filename.txt"],
                IgnoreInvalidOptions = true
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('t', optChar);
            Assert.IsNull(optArg);
            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual(GetOpt.InvalidOptChar, optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual("filename.txt", optArg);
        }

        [TestMethod]
        public void TestFilenameBeforeOptionGnuInOrderParsing_DoNotIgnoreInvalidOpts() {
            var opt = new GetOpt {
                Options = [],
                ShortOpts = "-t",
                AppArgs = ["filename.txt", "-t"],
                IgnoreInvalidOptions = false
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual(GetOpt.NonOptChar, optChar);
            Assert.AreEqual("filename.txt", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('t', optChar);
            Assert.IsNull(optArg);
        }

        [TestMethod]
        public void TestFilenameBeforeOptionGnuInOrderParsing() {
            var opt = new GetOpt {
                ShortOpts = "-t",
                Options = [],
                AppArgs = ["filename.txt", "-t"],
                IgnoreInvalidOptions = true
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual(GetOpt.NonOptChar, optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual("filename.txt", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('t', optChar);
            Assert.IsNull(optArg);
        }

        [TestMethod]
        public void TestFilenameBeforeOptionPosixParsing() {
            var opt = new GetOpt {
                ShortOpts = "t",
                Options = Array.Empty<Option>(),
                AppArgs = ["filename.txt", "-t"],
                IgnoreInvalidOptions = true
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual(GetOpt.InvalidOptChar, optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual("filename.txt", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('t', optChar);
            Assert.IsNull(optArg);
        }

        [TestMethod]
        public void TestFilenameBeforeOptionPosixParsing_DoNotIgnoreInvalidOpts() {
            var opt = new GetOpt {
                ShortOpts = "t",
                Options = [],
                AppArgs = ["filename.txt", "-t"],
                IgnoreInvalidOptions = false
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual(GetOpt.InvalidOptChar, optChar);
            Assert.AreEqual("filename.txt", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('t', optChar);
            Assert.IsNull(optArg);
        }

        [TestMethod]
        public void TestDoubleDashStopsParsing_True() {
            var opt = new GetOpt {
                AppArgs = ["-hc", "-v", "--", "--test", "-xzf"],
                DoubleDashStopsParsing = true, // this is true by default
                Options = [
                    new Option("help", ArgumentType.None, 'h'),
                    new Option("config", ArgumentType.Optional, 'c'),
                    new Option("verbose", ArgumentType.None, 'v'),
                    new Option("test", ArgumentType.None, 't'),
                    new Option("extract", ArgumentType.None, 'x'),
                    new Option("zip", ArgumentType.None, 'z'),
                    new Option("find", ArgumentType.None, 'f')
                ]
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('h', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('c', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('v', optChar);
            Assert.IsNull(optArg);

            // At this point, "--" should be encountered.
            // This is ignored and the next option is returned via optArg.
            // optChar should == 1

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual(GetOpt.NonOptChar, optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual("--test", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual(GetOpt.NonOptChar, optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual("-xzf", optArg);
        }

        [TestMethod]
        [ExpectedException(typeof(ParseException))]
        public void TestDoubleDashStopsParsing_and_IgnoreInvalidOptions_False() {
            var opt = new GetOpt {
                AppArgs = ["-hc", "-v", "--", "--test", "-xzf"],
                DoubleDashStopsParsing = false, // this is true by default
                IgnoreInvalidOptions = false, // this is default true
                Options = [
                    new Option("help", ArgumentType.None, 'h'),
                    new Option("config", ArgumentType.Optional, 'c'),
                    new Option("verbose", ArgumentType.None, 'v'),
                    new Option("test", ArgumentType.None, 't'),
                    new Option("extract", ArgumentType.None, 'x'),
                    new Option("zip", ArgumentType.None, 'z'),
                    new Option("find", ArgumentType.None, 'f')
                ]
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('h', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('c', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('v', optChar);
            Assert.IsNull(optArg);

            // At this point, "--" should be encountered.
            // This is will throw an exception if "IgnoreInvalidOptions" is false
            optChar = (char)opt.GetNextOpt(out optArg);
        }

        [TestMethod]
        public void TestDoubleDashStopsParsing_False() {
            var opt = new GetOpt {
                AppArgs = ["-hc", "-v", "--", "--test", "-xzf"],
                DoubleDashStopsParsing = false, // this is true by default
                Options = [
                    new("help", ArgumentType.None, 'h'),
                    new("config", ArgumentType.Optional, 'c'),
                    new("verbose", ArgumentType.None, 'v'),
                    new("test", ArgumentType.None, 't'),
                    new("extract", ArgumentType.None, 'x'),
                    new("zip", ArgumentType.None, 'z'),
                    new("find", ArgumentType.None, 'f')
                ]
            };

            var optChar = (char)opt.GetNextOpt(out var optArg);
            Assert.AreEqual('h', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('c', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('v', optChar);
            Assert.IsNull(optArg);

            // At this point, "--" should be encountered.
            // This is an invalid option and GetNextOpt should
            // return '?'

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual(GetOpt.InvalidOptChar, optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual("--", optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('t', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('x', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('z', optChar);
            Assert.IsNull(optArg);

            optChar = (char)opt.GetNextOpt(out optArg);
            Assert.AreEqual('f', optChar);
            Assert.IsNull(optArg);
        }

        [TestMethod]
        public void TestPowershellConvention_LongOptions() {
            var getopt = new GetOpt {
                Options = [
                    new Option("test", ArgumentType.None, '1'),
                    new Option("test2", ArgumentType.Optional, '2'),
                    new Option("test3", ArgumentType.Required, '3')
                ],
                AllowPowershellConventions = true,
                AppArgs = ["-test", "-1", "-test2", "-2", "-test2:arg", "-test2=arg", "-test2 arg", "-test2", "arg", "-test3:arg", "-test3=arg", "-test3 arg", "-test3", "arg", "-12", "-3", "arg"]
            };

            const string TestArg = "arg";

            var optChar = (char)getopt.GetNextOpt(out var optArg);
            Assert.AreEqual('1', optChar);
            Assert.IsNull(optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('1', optChar);
            Assert.IsNull(optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('2', optChar);
            Assert.IsNull(optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('2', optChar);
            Assert.IsNull(optArg);

            getopt.AllowWindowsConventions = true;
            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('2', optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual(TestArg, optArg);


            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('2', optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual(TestArg, optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('2', optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual(TestArg, optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('2', optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual(TestArg, optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('3', optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual(TestArg, optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('3', optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual(TestArg, optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('3', optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual(TestArg, optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('3', optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual(TestArg, optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('1', optChar);
            Assert.IsNull(optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('2', optChar);
            Assert.IsNull(optArg);

            optChar = (char)getopt.GetNextOpt(out optArg);
            Assert.AreEqual('3', optChar);
            Assert.IsNotNull(optArg);
            Assert.AreEqual(TestArg, optArg);
        }

        [TestMethod]
        public void TestOptionsWithLongerIntValues() {
            var getopt = new GetOpt {
                AppArgs = ["--long-one", "--long-two"],
                Options = [
                    new Option("long-one", ArgumentType.None, 0xbada55),
                    new Option("long-two", ArgumentType.None, 0xdeada55)
                ]
            };

            var optChar = getopt.GetNextOpt(out var optArg);
            Assert.AreEqual(0xbada55, optChar);
            Assert.IsNull(optArg);

            optChar = getopt.GetNextOpt(out optArg);
            Assert.AreEqual(0xdeada55, optChar);
            Assert.IsNull(optArg);
        }

        [TestMethod]
        public void TestConvertLongOptsToShortOpts() {
            var longOpts = new Option[] {
                new("version", ArgumentType.None, 'v'),
                new("help", ArgumentType.None, 'h'),
                new("config", ArgumentType.Required, 'c'),
                new("working-dir", ArgumentType.Optional, 'w'),
                new("console", ArgumentType.None, 'C')
            };

            var shortOpts = longOpts.ToShortOptString();

            Assert.IsNotNull(shortOpts);
            Assert.IsFalse(shortOpts?.Length == 0);
            Assert.IsTrue(shortOpts?.Length == 7);
            Assert.AreEqual(shortOpts, "vhc:w;C");
        }

        [TestMethod]
        public void TestConvertLongOptsToShortOptsWithFailure() {
            var emptyLongOpts = Array.Empty<Option>();
            var nullLongOpts = default(Option[]);

            Assert.IsNotNull(emptyLongOpts.ToShortOptString());
            Assert.IsTrue(string.IsNullOrEmpty(emptyLongOpts.ToShortOptString()));
            Assert.IsNotNull(nullLongOpts!.ToShortOptString());
            Assert.IsTrue(string.IsNullOrEmpty(emptyLongOpts.ToShortOptString()));
        }

        [TestMethod]
        public void TestSupportForNonOptions() {
            var getopt = new GetOpt {
                AppArgs = ["filename.txt", "--long-one", "--long-two"],
                Options = [
                    new Option("long-one", ArgumentType.None, '1'),
                    new Option("long-two", ArgumentType.None, '2')
                ],
                ShortOpts = "-12"
            };

            var optChar = getopt.GetNextOpt(out var optArg);
            Assert.AreEqual(GetOpt.NonOptChar, optChar);
            Assert.AreEqual("filename.txt", optArg);

            optChar = getopt.GetNextOpt(out optArg);
            Assert.AreEqual('1', optChar);
            Assert.IsNull(optArg);

            optChar = getopt.GetNextOpt(out optArg);
            Assert.AreEqual('2', optChar);
            Assert.IsNull(optArg);
        }

    }
}
