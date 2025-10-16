/*
 * FTP client program
 * Johnathan Green (jag7632@rit.edu)
 */
using System.Text.RegularExpressions;
using System;
using System.IO;
using System.Net.Sockets;
using System.Net;
using System.Net.NetworkInformation;
using FTP;


class Program
{
    // The prompt
    public const string PROMPT = "FTP> ";

    // Information to parse commands
    public static readonly string[] COMMANDS = { "ascii",
                        "binary",
                        "cd",
                        "cdup",
                        "debug",
                        "dir",
                        "get",
                        "help",
                        "passive",
                        "pwd",
                        "quit" };

public const int ASCII = 0;
public const int BINARY = 1;
public const int CD = 2;
public const int CDUP = 3;
public const int DEBUG = 4;
public const int DIR = 5;
public const int GET = 6;
public const int HELP = 7;
public const int PASSIVE = 8;
public const int PWD = 9;
public const int QUIT = 10;


// Help message

public static readonly String[] HELP_MESSAGE = {
"ascii      --> Set ASCII transfer type",
"binary     --> Set binary transfer type",
"cd <path>  --> Change the remote working directory",
"cdup       --> Change the remote working directory to the",
    "               parent directory (i.e., cd ..)",
"debug      --> Toggle debug mode",
"dir        --> List the contents of the remote directory",
"get path   --> Get a remote file",
"help       --> Displays this text",
"passive    --> Toggle passive/active mode",
"pwd        --> Print the working directory on the server",
"quit       --> Close the connection to the server and terminate"};
static void Main(string[] args)
    {
        bool eof = false;
        String input = null;

        // Handle the command line stuff

        if (args.Length < 2 || args[0] != "Ftp")
        {
            Console.Error.WriteLine("Usage: Ftp server");
            Environment.Exit( 1 );
        }

        int port = 2121;
        if (args.Length == 3)
        {
            Console.WriteLine("Using port " + args[2]);
            port = int.Parse(args[2]);

        }
        Ftp ftpClient = new Ftp(args[1], port);
        // Command line is done - accept commands
        do
        {
            try
            {
                Console.Write(PROMPT);
                input = Console.ReadLine();
            }
            catch (Exception e)
            {
                eof = true;
            }

            // Keep going if we have not hit end of file
            if (!eof && input.Length > 0)
            {
                int cmd = -1;
                string[] argv = Regex.Split(input, "\\s+");

                // What command was entered?
                for (int i = 0; i < COMMANDS.Length && cmd == -1; i++)
                {
                    if (COMMANDS[i].Equals(argv[0], StringComparison.CurrentCultureIgnoreCase))
                    {
                        cmd = i;
                    }
                }

                // Execute the command
                switch (cmd)
                {
                    case ASCII:
                        ftpClient.SetAsciiMode();
                        break;

                    case BINARY:
                        ftpClient.SetBinaryMode();
                        break;

                    case CD:
                        ftpClient.ChangeDirectory(argv[1]);
                        break;

                    case CDUP:
                        ftpClient.UpDirectory();
                        break;

                    case DEBUG:
                        ftpClient.debug = !ftpClient.debug;
                        Console.WriteLine($"Debug mode {(ftpClient.debug ? "enabled" : "disabled")}");
                        break;

                    case DIR:
                        ftpClient.ListDirectory();
                        break;

                    case GET:
                        ftpClient.getFile(argv[1]);
                        break;

                    case HELP:
                        for (int i = 0; i < HELP_MESSAGE.Length; i++)
                        {
                            Console.WriteLine(HELP_MESSAGE[i]);
                        }
                        break;

                    case PASSIVE:
                        ftpClient.passive = !ftpClient.passive;
                        Console.WriteLine("Transfer mode: " + (ftpClient.passive ? "Passive" : "Active"));
                        break;


                    case PWD:
                        ftpClient.PrintWorkingDirectory();
                        break;

                    case QUIT:
                        ftpClient.quit();
                        eof = true;
                        break;

                    default:
                        Console.WriteLine("Invalid command");
                        break;
                }
            }
        } while (!eof);
    }
}
