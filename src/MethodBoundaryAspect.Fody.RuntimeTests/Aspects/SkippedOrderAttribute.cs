using MethodBoundaryAspect.Fody.Attributes;

namespace MethodBoundaryAspect.Fody.RuntimeTests.Aspects
{
    [AspectSkipProperties(true)]
    public sealed class SkippedOrderAttribute : OnMethodBoundaryAspect
    {
        public override void OnEntry(MethodExecutionArgs arg) => GenericOrderLog.Add("Skipped");
    }

    /// <summary>
    /// Overrides no aspect method, so it is not woven.
    /// </summary>
    public sealed class EmptyOrderAttribute : OnMethodBoundaryAspect
    {
    }
}
