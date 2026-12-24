using System.Threading;
using MethodBoundaryAspect.Fody.Attributes;

namespace MethodBoundaryAspect.Fody.RuntimeTests.Aspects
{
    /// <summary>
    /// Lets OnException of one aspect run while OnExit of another one is still running. Tests using it belong to the
    /// collection <c>[Collection(nameof(AsyncOverlap))]</c>.
    /// </summary>
    public static class AsyncOverlap
    {
        public static ManualResetEventSlim ExitStarted;
        public static ManualResetEventSlim ExceptionHandled;
        public static object TagInOnExit;
        public static object ReturnValueInOnExit;
        public static object TagInOnException;

        public static void Reset()
        {
            ExitStarted = new ManualResetEventSlim();
            ExceptionHandled = new ManualResetEventSlim();
            TagInOnExit = ReturnValueInOnExit = TagInOnException = null;
        }
    }

    public class OverlapExitAttribute : OnMethodBoundaryAspect
    {
        public override void OnEntry(MethodExecutionArgs arg) => arg.MethodExecutionTag = "exit";

        public override void OnExit(MethodExecutionArgs arg)
        {
            AsyncOverlap.ExitStarted.Set();
            AsyncOverlap.ExceptionHandled.Wait(10000);
            AsyncOverlap.TagInOnExit = arg.MethodExecutionTag;
            AsyncOverlap.ReturnValueInOnExit = arg.ReturnValue;
        }
    }

    public class OverlapExceptionAttribute : OnMethodBoundaryAspect
    {
        public override void OnEntry(MethodExecutionArgs arg) => arg.MethodExecutionTag = "exception";

        public override void OnException(MethodExecutionArgs arg)
        {
            AsyncOverlap.TagInOnException = arg.MethodExecutionTag;
            AsyncOverlap.ExceptionHandled.Set();
        }
    }

    /// <summary>
    /// The exception is thrown before the first await: OnException runs before OnExit on the same thread.
    /// </summary>
    public class FailedFlagAttribute : OnMethodBoundaryAspect
    {
        public static object TagInOnExit;
        public static System.Exception ExceptionInOnExit;

        public override void OnException(MethodExecutionArgs arg) => arg.MethodExecutionTag = "failed";

        public override void OnExit(MethodExecutionArgs arg)
        {
            TagInOnExit = arg.MethodExecutionTag;
            ExceptionInOnExit = arg.Exception;
        }
    }
}
