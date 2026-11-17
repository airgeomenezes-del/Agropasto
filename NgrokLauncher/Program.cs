
using System;
using System.Diagnostics;
using System.Threading;

namespace NgrokLauncher
{
    internal class Program
    {
        private static Process? ngrokProcess;

        static void Main(string[] args)
        {
            try
            {
                var inicio = new ProcessStartInfo
                {
                    FileName = "ngrok",
                    Arguments = "http 5125",
                    UseShellExecute = false,
                    CreateNoWindow = false
                };

                ngrokProcess = Process.Start(inicio);

                if (ngrokProcess == null)
                {
                    Console.WriteLine("Não foi possível iniciar o ngrok.");
                    return;
                }

                Console.WriteLine("Ngrok iniciado na porta 5125.");
                Console.WriteLine("Pressione Ctrl+C para encerrar.");

                ngrokProcess.WaitForExit();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erro ao iniciar ngrok: " + ex.Message);
                Console.ReadKey();
            }
        }
    }
}
