/*
 * FTP client class
 * Johnathan Green (jag7632@rit.edu)
 */
using System.Text.RegularExpressions;
using System;
using System.IO;
using System.Net.Sockets;
using System.Net;
using System.Net.NetworkInformation;

namespace FTP
{
    class Ftp
    {

    static TcpClient controlClient;
    static NetworkStream controlStream;
    static StreamReader reader;
    static StreamWriter writer;
    public bool debug = false;
    public bool passive = false;
 
    /* 
    Initializes a new instance of the Ftp class, connecting to the specified FTP server.
    param server: The hostname or IP address of the FTP server
    param port:The port number to use for the FTP connection.
    */
    public Ftp(string server, int port)
        {
            //Scanner in = new Scanner( System.in );
            bool eof = false;
            String input = null;

            // Handle the command line stuff

            controlClient = new TcpClient(server, port);
            controlStream = controlClient.GetStream();
            reader = new StreamReader(controlStream);
            writer = new StreamWriter(controlStream) { AutoFlush = true };

            ReadResponse(debug);

            // Log in anonymously
            SendCommand("USER anonymous", debug);
            ReadResponse(debug);

            SendCommand("PASS jag7632@rit.edu", debug);
            ReadResponse(debug);
            
        }
        
    /*
    Sets the FTP transfer mode to ASCII. 
    Sends the "TYPE A" command to the FTP server
    */
    public void SetAsciiMode()
        {
            Console.WriteLine("Setting transfer type to ASCII...");
            SendCommand("TYPE A", debug);
            ReadResponse(debug);
        }
        
    /*
    Sets the FTP transfer mode to Binary. 
    Sends the "TYPE I" command to the FTP server
    */
    public void SetBinaryMode()
        {
            Console.WriteLine("Setting transfer type to Binary...");
            SendCommand("TYPE I", debug);
            ReadResponse(debug);
        }
        
    /*
    Changes the remote working directory. 
    Sends the "CWD <path>" command to the FTP server
    param path: The path to change to
    */
    public void ChangeDirectory(string path)
        {
            Console.WriteLine("Directory changing to " + path);
            SendCommand("CWD " + path, debug);
            ReadResponse(debug);
        }
        
    /*
    Changes the remote working directory to the parent directory. 
    Sends the "CDUP" command to the FTP server
    */
    public void UpDirectory()
        {
            Console.WriteLine("Going to parent directory");
            SendCommand("CDUP", debug);
            ReadResponse(debug);
        }
        
    /*
    Prints the remote working directory.
    Sends the "PWD" command to the FTP server
    */
    public void PrintWorkingDirectory()
        {
            Console.WriteLine("Current directory: ");
            SendCommand("PWD", debug);
            ReadResponse(debug);
        }
        
    /*
    Closes the connection to the FTP server.
    Sends the "QUIT" command to the FTP server
    */
    public void quit()
        {
            Console.WriteLine("Closing connection...");
            SendCommand("QUIT", debug);
            controlClient.Close();
        }
    
    /*
    Retrieves a file from the FTP server.
    If the FTP connection is in passive mode, the file is retrieved using EPSV.
    If the FTP connection is in active mode, the file is retrieved using PORT.
    param filename: The name of the file to retrieve
    */
    public void getFile(string filename)
        {
            Console.WriteLine("Getting file " + filename);
            if (passive)
            {
                SendCommand("EPSV", debug);
                string pasvResponse = reader.ReadLine();
                Console.WriteLine(pasvResponse);
                var match = Regex.Match(pasvResponse, @"\(\|\|\|(\d+)\|\)");
                int port = int.Parse(match.Groups[1].Value);
                string serverIP = ((IPEndPoint)controlClient.Client.RemoteEndPoint).Address.ToString();
                TcpClient dataClient = new TcpClient(serverIP, port);
                SendCommand("RETR " + filename, debug);
                ReadResponse(debug);
                using (NetworkStream dataStream = dataClient.GetStream())
                using (FileStream fileStream = new FileStream(filename, FileMode.Create))
                {
                    dataStream.CopyTo(fileStream);
                }
                dataClient.Close();
                ReadResponse(debug);
                Console.WriteLine($"Downloaded file: " + filename);
                controlClient.Close();
            }
            else
            {
                IPAddress localIP = null;
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus == OperationalStatus.Up && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback && ni.Description.ToLower() != "virtual" && ni.Description.ToLower() != "tunnel")
                    {
                        foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                        {
                            if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address) && !ua.Address.ToString().StartsWith("169.254"))
                            {
                                localIP = ua.Address;
                                break;
                            }
                        }
                    }
                }
                if (localIP == null)
                {
                    throw new Exception("Unable to find local IP address.");
                }
                TcpListener listener = new TcpListener(localIP, 0);
                listener.Start();
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                byte[] ipParts = localIP.GetAddressBytes();
                int p1 = port / 256;
                int p2 = port % 256;
                string portCommand = $"PORT {ipParts[0]},{ipParts[1]},{ipParts[2]},{ipParts[3]},{p1},{p2}";
                SendCommand(portCommand, debug);
                ReadResponse(debug);
                SendCommand("RETR " + filename, debug);
                ReadResponse(debug);
                using (NetworkStream dataStream = listener.AcceptTcpClient().GetStream())
                using (FileStream fileStream = new FileStream(filename, FileMode.Create))
                {
                    dataStream.CopyTo(fileStream);
                }
                listener.Stop();
                ReadResponse(debug);
            }
        }

        /*
        Lists the contents of the remote directory.
        If the FTP connection is in passive mode, the directory is listed using EPSV.
        If the FTP connection is in active mode, the directory is listed using PORT.
        */
        public void ListDirectory()
        {
            if (passive)
            {
                SendCommand("EPSV", debug);
                string pasvResponse = reader.ReadLine();
                Console.WriteLine(pasvResponse);
                var match = Regex.Match(pasvResponse, @"\(\|\|\|(\d+)\|\)");
                int port = int.Parse(match.Groups[1].Value);
                string serverIP = ((IPEndPoint)controlClient.Client.RemoteEndPoint).Address.ToString();
                TcpClient dataClient = new TcpClient(serverIP, port);
                Console.WriteLine("Listing directory contents...");
                SendCommand("LIST", debug);
                ReadResponse(debug);
                using (StreamReader dataReader = new StreamReader(dataClient.GetStream()))
                {
                    Console.WriteLine(dataReader.ReadToEnd());
                }
                dataClient.Close();
                ReadResponse(debug);
            }
            else
            {
                IPAddress localIP = null;
                foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus == OperationalStatus.Up && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback && ni.Description.ToLower() != "virtual" && ni.Description.ToLower() != "tunnel")
                    {
                        foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                        {
                            if (ua.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ua.Address) && !ua.Address.ToString().StartsWith("169.254"))
                            {
                                localIP = ua.Address;
                                break;
                            }
                        }
                    }
                }
                if (localIP == null)
                {
                    throw new Exception("Unable to find local IP address.");
                }
                TcpListener listener = new TcpListener(localIP, 0);
                listener.Start();
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                byte[] ipParts = localIP.GetAddressBytes();
                int p1 = port / 256;
                int p2 = port % 256;
                string portCommand = $"PORT {ipParts[0]},{ipParts[1]},{ipParts[2]},{ipParts[3]},{p1},{p2}";
                SendCommand(portCommand, debug);
                ReadResponse(debug);
                Console.WriteLine("Listing directory contents...");
                SendCommand("LIST", debug);
                ReadResponse(debug);
                using (NetworkStream dataStream = listener.AcceptTcpClient().GetStream())
                {
                    using (StreamReader dataReader = new StreamReader(dataStream))
                    {
                        Console.WriteLine(dataReader.ReadToEnd());
                    }
                }
                listener.Stop();
                ReadResponse(debug);
            }

        }

    /*
    Sends a command to the FTP server.
    param command: The command to send
    param debug: Whether to print the command sent
    */
    static void SendCommand(string command, bool debug)
        {
            if (debug)
            {
                Console.WriteLine("--> [Sending] " + command);
            }
            writer.WriteLine(command);
        }

    /*
    Reads a response from the FTP server.
    param debug: Whether to print the response received
    */
    static void ReadResponse(bool debug)
    {
        bool done = false;
        string response = null;
        while (!done)
        {
            response = reader.ReadLine();
            if (debug)
            {
                Console.WriteLine("<-- [Received] " + response);
            }
            else
            {
                Console.WriteLine(response);
            }
            if (!response.StartsWith("220-", StringComparison.CurrentCultureIgnoreCase) && !response.StartsWith("230-", StringComparison.CurrentCultureIgnoreCase))
            {
                done = true;
                
            }
        }
    }
    }
}