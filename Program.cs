
using System;
using System.IO;
using System.Text;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;

class KernelLogger
{
    static TraceEventSession? session;
    static StreamWriter? writer;
    static readonly object logLock = new();

    static void Main()
    {
        Console.Title = "KernelLogger";

        string logDirectory = Path.Combine(
            AppContext.BaseDirectory, "Logs");

        Directory.CreateDirectory(logDirectory);

        string logFile = Path.Combine(
            logDirectory,
            $"KernelLog_{DateTime.Now:yyyyMMdd_HHmmss}.csv");

        writer = new StreamWriter(logFile, false, Encoding.UTF8);

        writer.WriteLine(
            "Timestamp,Event,ProcessID,ThreadID,Details");

        writer.Flush();

        Console.WriteLine("==============================");
        Console.WriteLine("       KERNEL LOGGER");
        Console.WriteLine("==============================");
        Console.WriteLine("Status: Starting");
        Console.WriteLine($"Log: {logFile}");
        Console.WriteLine("==============================");

        try
        {
            if (!TraceEventSession.IsElevated())
            {
                Console.WriteLine(
                    "Administrator privileges required.");
                return;
            }

            session = new TraceEventSession("KernelLoggerSession");

            session.StopOnDispose = true;

            session.Source.Kernel.ProcessStart += data =>
            {
                WriteLog(
                    "PROCESS_START",
                    data.ProcessID,
                    0,
                    data.ProcessName
                );
            };

            session.Source.Kernel.ProcessStop += data =>
            {
                WriteLog(
                    "PROCESS_STOP",
                    data.ProcessID,
                    0,
                    data.ProcessName
                );
            };

            session.Source.Kernel.ThreadStart += data =>
            {
                WriteLog(
                    "THREAD_START",
                    data.ProcessID,
                    data.ThreadID,
                    "Thread created"
                );
            };

            session.Source.Kernel.ImageLoad += data =>
            {
                WriteLog(
                    "IMAGE_LOAD",
                    data.ProcessID,
                    0,
                    data.FileName
                );
            };

            session.EnableKernelProvider(
                KernelTraceEventParser.Keywords.Process |
                KernelTraceEventParser.Keywords.Thread |
                KernelTraceEventParser.Keywords.ImageLoad
            );

            Console.WriteLine("Status: RUNNING");
            Console.WriteLine("Monitoring kernel events...");
            Console.WriteLine("Press CTRL+C to stop.");

            Console.CancelKeyPress += (sender, args) =>
            {
                args.Cancel = true;
                session?.Stop();
            };

            session.Source.Process();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Logger error: " + ex.Message);
        }
        finally
        {
            session?.Dispose();

            writer?.Flush();
            writer?.Dispose();

            Console.WriteLine("KernelLogger stopped.");
        }
    }

    static void WriteLog(
        string eventName,
        int processId,
        int threadId,
        string details)
    {
        lock (logLock)
        {
            string timestamp = DateTime.Now.ToString(
                "yyyy-MM-dd HH:mm:ss.fff");

            string safeDetails = details
                .Replace("\"", "\"\"")
                .Replace("\r", " ")
                .Replace("\n", " ");

            string line =
                $"\"{timestamp}\"," +
                $"\"{eventName}\"," +
                $"{processId}," +
                $"{threadId}," +
                $"\"{safeDetails}\"";

            writer?.WriteLine(line);
            writer?.Flush();

            Console.WriteLine(
                $"[{timestamp}] {eventName} | PID: {processId}");
        }
    }
}
