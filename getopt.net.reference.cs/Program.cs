using System;

namespace getopt.net.reference.cs {

    using System.IO;

    /// <summary>
    /// Demonstrates legacy getopt parsing, command scopes, generated help and file input in C#.
    /// </summary>
    internal class Program {

        /// <summary>
        /// Parses the sample CLI and either handles configuration actions or prints a file.
        /// </summary>
        /// <param name="args">Command-line tokens passed to the sample application.</param>
        /// <returns>Zero for success, one for a missing action or file argument, two for a nonexistent file, and three for an unknown command.</returns>
        /// <remarks>
        /// Unknown-command errors are handled explicitly; other parser and file-access failures propagate.
        /// </remarks>
        static int Main(string[] args) {
            var getopt = new GetOpt {
                AppArgs = args,
                Options = new[] {
                    new Option("help",      ArgumentType.None,      'h', "Displays this help text."),
                    new Option("version",   ArgumentType.None,      'v', "Displays the version of this program."),
                    new Option("file",      ArgumentType.Required,  'f', "Reads the file back to stdout. The file is read into a local buffer and then printed out. Also I created this really long description to show that getopt.net can handle long descriptions."),
                },
                Commands = new[] {
                    new MainCommand(
                        "config",
                        "Manages the application's configuration.",
                        "cp",
                        new Option("create", ArgumentType.None, 'c', "Creates a new configuration."),
                        new Option("purge",  ArgumentType.None, 'p', "Deletes the existing configuration.")
                    )
                },
                ShortOpts = "hvf:t;", // the last option isn't an error!
                AllowParamFiles = true,
                AllowWindowsConventions = true,
                AllowPowershellConventions = true,
                CaseInsensitiveMatching = true,
                IgnoreInvalidOptions = false
            };

            var optChar = 0;
            var fileToRead = string.Empty;
            var commandHandled = false;

            try {
                while ((optChar = getopt.GetNextOpt(out var optArg)) != -1) {
                    switch (optChar) {
                        case 'h':
                            PrintHelp(getopt);
                            return 0;
                        case 'v':
                            PrintVersion();
                            return 0;
                        case 'f':
                            fileToRead = optArg;
                            break;
                        case 't':
                            Console.WriteLine($"You passed the option 't' with the argument { (optArg ?? "(no argument supplied)") }");
                            break;
                        case 'c' when getopt.SelectedCommand?.Name == "config":
                            Console.WriteLine("Creating a new configuration...");
                            commandHandled = true;
                            break;
                        case 'p' when getopt.SelectedCommand?.Name == "config":
                            Console.WriteLine("Purging the existing configuration...");
                            commandHandled = true;
                            break;
                    }
                }
            } catch (CommandMisspeltException exception) {
                Console.Error.WriteLine($"Unknown command '{exception.Command}'. Did you mean: {string.Join(", ", exception.PossibleCommands)}?");
                return 3;
            } catch (CommandNotFoundException exception) {
                Console.Error.WriteLine($"Unknown command '{exception.Command}'.");
                return 3;
            }

            if (getopt.SelectedCommand is not null) {
                if (!commandHandled) {
                    Console.Error.WriteLine($"No action was provided for the '{getopt.SelectedCommand.Name}' command.");
                    return 1;
                }

                return 0;
            }

            if (string.IsNullOrEmpty(fileToRead)) {
                Console.Error.WriteLine("No file to read. Exiting...");
                return 1;
            }

            if (!File.Exists(fileToRead)) {
                Console.Error.WriteLine($"{ fileToRead } doesn't exist! Exiting..");
                return 2;
            }

            Console.WriteLine($"Got file: { fileToRead }");
            Console.WriteLine(File.ReadAllText(fileToRead));
            return 0;
        }

        /// <summary>
        /// Writes the sample's global options, commands and application metadata to standard output.
        /// </summary>
        /// <param name="getopt">The configured parser whose declarations are rendered.</param>
        static void PrintHelp(GetOpt getopt) {
            Console.WriteLine(getopt.GenerateHelpText(new HelpTextConfig {
                ApplicationName = "getopt.net reference",
                ApplicationVersion = "v1.1.0",
                FooterText = "Examples: myapp config --create | myapp config --purge",
                OptionConvention = OptionConvention.GnuPosix,
                ShowSupportedConventions = true,
                CopyrightDate = new DateTime(2023, 1, 1),
                CopyrightHolder = "Simon Cahill (contact@simonc.eu)"
            }));
        }

        /// <summary>
        /// Writes the reference application's version to standard output.
        /// </summary>
        static void PrintVersion() {
            Console.WriteLine("myapp v1.1.0");
        }
    }
}
