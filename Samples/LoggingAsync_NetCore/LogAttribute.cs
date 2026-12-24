using System;
using System.Diagnostics;
using System.Threading.Tasks;
using MethodBoundaryAspect.Fody.Attributes;
using Microsoft.Extensions.Logging;

namespace LoggingAsync_NetCore
{
    /// <summary>
    /// Logs the call of a method, its result or exception and how long it took. Works for synchronous methods and for
    /// async methods returning Task or Task&lt;T&gt; (for ValueTask see docs/async-methods.md of the repository).
    /// </summary>
    public sealed class LogAttribute : OnMethodBoundaryAspect
    {
        // An attribute cannot get services from a container, so the application sets the logger factory at its start.
        public static ILoggerFactory LoggerFactory { get; set; }

        public override void OnEntry(MethodExecutionArgs args)
        {
            GetLogger(args).LogInformation("{Method}({Arguments}) started", args.Method.Name, string.Join(", ", args.Arguments));

            // Data of a call belongs into the tag, not into a field of the aspect.
            args.MethodExecutionTag = Stopwatch.StartNew();
        }

        public override void OnExit(MethodExecutionArgs args)
        {
            // copied into variables for the continuation below, which runs later
            var logger = GetLogger(args);
            var method = args.Method.Name;
            var stopwatch = (Stopwatch)args.MethodExecutionTag;

            if (args.ReturnValue is Task task)
            {
                // An async method calls OnExit when it returns its task, the work is usually not done yet: log when the
                // task has finished. A failure is logged in OnException.
                task.ContinueWith(
                    _ => logger.LogInformation("{Method} finished after {Elapsed} ms", method, stopwatch.ElapsedMilliseconds),
                    TaskContinuationOptions.OnlyOnRanToCompletion | TaskContinuationOptions.ExecuteSynchronously);
                return;
            }

            logger.LogInformation("{Method} returned {Result} after {Elapsed} ms", method, args.ReturnValue, stopwatch.ElapsedMilliseconds);
        }

        // Called for synchronous methods and for failures of the asynchronous work. The exception is rethrown.
        public override void OnException(MethodExecutionArgs args)
        {
            var stopwatch = (Stopwatch)args.MethodExecutionTag;
            GetLogger(args).LogError("{Method} failed after {Elapsed} ms: {Message}",
                args.Method.Name, stopwatch.ElapsedMilliseconds, args.Exception.Message);
        }

        private static ILogger GetLogger(MethodExecutionArgs args) => LoggerFactory.CreateLogger(args.Method.DeclaringType);
    }
}
