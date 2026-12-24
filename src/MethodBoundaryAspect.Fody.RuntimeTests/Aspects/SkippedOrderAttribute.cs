using MethodBoundaryAspect.Fody.Attributes;

namespace MethodBoundaryAspect.Fody.RuntimeTests.Aspects
{
    [AspectSkipProperties(true)]
    public sealed class SkippedOrderAttribute : OnMethodBoundaryAspect
    {
        public override void OnEntry(MethodExecutionArgs arg) => GenericOrderLog.Add("Skipped");
    }
}
