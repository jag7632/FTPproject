/*
 * FTP server class
 * Johnathan Green (jag7632@rit.edu)
 */

using System.Net;
using System.Net.Sockets;

namespace FTPSERVER
{
    class FtpServer
    {
        private TcpListener controlListener;
        string welcomeMessage = "220 Welcome to FTP Server";
        private string lastIP = null;
        private int lastPort = -1;

        TcpListener passiveListener = null;
        IPEndPoint passiveEndPoint = null;
        IPAddress passiveIP = null;
        
        public void Start(int port = 2121)
        {
            controlListener = new TcpListener(IPAddress.Any, port);
            controlListener.Start();
            Console.WriteLine($"FTP Server started on port {port}");

            while (true)
            {
                var client = controlListener.AcceptTcpClient();
                var clientThread = new Thread(() => HandleClient(client));
                clientThread.Start();
            }
        }

        private void HandleClient(object obj)
        {
            var client = (TcpClient)obj;
            var clientStream = client.GetStream();
            var reader = new StreamReader(clientStream);
            var writer = new StreamWriter(clientStream);
            writer.AutoFlush = true;
            writer.WriteLine(welcomeMessage);

            string? username = null;
            bool auth = true;
            bool binaryMode = true;
            bool passiveMode = false;
            while (client.Connected)
            {
                string command = reader.ReadLine();
                if (command == null) { break; }
                Console.WriteLine($"Command received: {command}");
                string[] commandparts = command.Split(' ');
                string commandargs = string.Join(' ', commandparts.Skip(1));
                if (commandparts[0] == "TYPE")
                {
                    commandparts[0] = "TYPE " + commandargs;
                }
                switch (commandparts[0])
                {
                    case "USER":
                        username = commandargs;
                        writer.WriteLine("331 Username ok, need password");
                        if (username == "ftp")
                        {
                            auth = true;
                        }
                        break;
                    case "PASS":
                        if (username == null)
                        {
                            writer.WriteLine("503 Bad sequence of commands");
                            break;
                        }
                        writer.WriteLine("230 Login successful");
                        auth = true;
                        break;
                    case "QUIT":
                        client.Close();
                        client.Dispose();
                        Environment.Exit( 1 );
                        break;
                    case "LIST":
                        if (!auth)
                        {
                            writer.WriteLine("530 Not logged in");
                            break;
                        }
                        writer.WriteLine("150 Opening data connection for directory list");
                        if (passiveMode)
                        {
                            SendDirListPassive();
                        }
                        else
                        {
                            SendDirListActive(lastIP, lastPort);
                        }
                        writer.WriteLine("226 Directory send OK");
                        break;
                    case "RETR":
                        Console.WriteLine(Directory.GetCurrentDirectory() + "/" + commandargs);
                        if (!auth)
                        {
                            writer.WriteLine("530 Not logged in");
                            break;
                        }
                        if (!binaryMode)
                        {
                            writer.WriteLine("Switching to binary mode");
                            binaryMode = true;
                        }
                        writer.WriteLine("150 Opening data connection for file transfer");
                        if (passiveMode)
                        {
                            SendFilePassive(commandargs);
                        }
                        else
                        {
                            SendFileActive(lastIP, lastPort, commandargs);
                        }
                        writer.WriteLine("226 File send OK");
                        break;
                    case "PWD":
                        string currentDirectory = Directory.GetCurrentDirectory();
                        writer.WriteLine($"257 \"{currentDirectory}\" is current directory");
                        break;
                    case "TYPE I":
                        binaryMode = true;
                        writer.WriteLine("200 Switching to Binary mode");
                        break;
                    case "TYPE A":
                        binaryMode = false;
                        writer.WriteLine("200 Switching to ASCII mode");
                        break;
                    case "PORT":
                        string[] ipParts = commandargs.Split(',');
                        lastIP = $"{ipParts[0]}.{ipParts[1]}.{ipParts[2]}.{ipParts[3]}";
                        lastPort = int.Parse(ipParts[4]) * 256 + int.Parse(ipParts[5]);
                        writer.WriteLine("200 PORT command successful");
                        break;
                    case "PASV":
                        passiveListener?.Stop();
                        passiveIP = ((IPEndPoint)client.Client.LocalEndPoint).Address;
                        passiveListener = new TcpListener(passiveIP, 0);
                        passiveListener.Start();

                        passiveEndPoint = (IPEndPoint)passiveListener.LocalEndpoint;
                        int p1 = passiveEndPoint.Port / 256;
                        int p2 = passiveEndPoint.Port % 256;
                        writer.WriteLine($"227 Entering Passive Mode ({passiveIP}, {p1}, {p2})");
                        break;
                    case "EPSV":
                        passiveListener?.Stop();
                        passiveIP = ((IPEndPoint)client.Client.LocalEndPoint).Address;
                        passiveListener = new TcpListener(passiveIP, 0);
                        passiveListener.Start();

                        passiveEndPoint = (IPEndPoint)passiveListener.LocalEndpoint;
                        int port = passiveEndPoint.Port;
                        writer.WriteLine($"229 Entering Extended Passive Mode (|||{port}|)");
                        break;
                    default:
                        writer.WriteLine("502 Command not implemented");
                        break;

                }
            }
        }

        /*
        Lists the contents of the remote directory to a remote client via active TCP connection.
        param IPAddress: The IP address of the remote client.
        param port: The port number to connect to.
        */
        private void SendDirListActive(string IPAddress, int port)
        {
            TcpClient dataClient = new TcpClient();
            dataClient.Connect(IPAddress, port);

            NetworkStream dataStream = dataClient.GetStream();
            StreamWriter dataWriter = new StreamWriter(dataStream);
            dataWriter.AutoFlush = true;
            string[] dirList = Directory.GetDirectories(Directory.GetCurrentDirectory());
            string[] fileList = Directory.GetFiles(Directory.GetCurrentDirectory());
            string response = "";
            foreach (string dir in dirList)
            {
                response += $"257 \"{dir}\" is a directory\n";
            }
            foreach (string file in fileList)
            {
                response += $"226 \"{file}\" is a file\n";
            }
            dataWriter.WriteLine(response);
            dataClient.Close();
        }

        /*
        Lists the contents of the remote directory to a remote client via passive TCP connection.
        */
        private void SendDirListPassive()
        {
            TcpClient dataClient = passiveListener.AcceptTcpClient();

            NetworkStream dataStream = dataClient.GetStream();
            StreamWriter dataWriter = new StreamWriter(dataStream);
            dataWriter.AutoFlush = true;
            string[] dirList = Directory.GetDirectories(Directory.GetCurrentDirectory());
            string[] fileList = Directory.GetFiles(Directory.GetCurrentDirectory());
            string response = "";
            foreach (string dir in dirList)
            {
                dataWriter.WriteLine($"257 \"{dir}\" is a directory\n");
            }
            foreach (string file in fileList)
            {
                dataWriter.WriteLine($"226 \"{file}\" is a file\n");
            }
            //dataWriter.WriteLine(response);
            dataWriter.Close();
            dataClient.Close();
            passiveListener.Stop();
        }

        /*
        Sends a file to a remote client via active TCP connection.
        param IPAddress: The IP address of the remote client.
        param port: The port number to connect to. 
        param fileName: The name of the file to send.
        */
        private void SendFileActive(string IPAddress, int port, string fileName)
        {
            TcpClient dataClient = new TcpClient();
            dataClient.Connect(IPAddress, port);

            NetworkStream dataStream = dataClient.GetStream();
            StreamWriter dataWriter = new StreamWriter(dataStream);
            dataWriter.AutoFlush = true;
            FileStream fileStream = File.OpenRead(fileName);
            if (fileStream == null)
            {
                dataWriter.WriteLine("550 File not found");
                return;
            }
            fileStream.CopyTo(dataStream);
            fileStream.Close();
            dataClient.Close();
        } 

        /*
        Sends a file to a remote client via passive TCP connection.
        param fileName: The name of the file to send.
        */
        private void SendFilePassive(string fileName)
        {
            TcpClient dataClient = passiveListener.AcceptTcpClient();

            NetworkStream dataStream = dataClient.GetStream();
            StreamWriter dataWriter = new StreamWriter(dataStream);
            dataWriter.AutoFlush = true;
            FileStream fileStream = File.OpenRead(fileName);
            fileStream.CopyTo(dataStream);
            fileStream.Close();
            dataClient.Close();
        }
    }
}