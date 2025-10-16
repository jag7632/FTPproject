/*
 * FTP Server program
 * Johnathan Green (jag7632@rit.edu)
 */
class Program
{
    static void Main(string[] args)
    {

        var server = new FTPSERVER.FtpServer();
        server.Start();
    }
}