using System;
using System.Threading.Tasks;
using MethodBoundaryAspect.Fody.RuntimeTests.Aspects;

#pragma warning disable CS1998 // async method without await

namespace MethodBoundaryAspect.Fody.RuntimeTests.Targets
{
    public class AsyncOverlapMethods
    {
        [OverlapExit, OverlapException]
        public async Task FailDuringOnExit()
        {
            await Task.Run(() => AsyncOverlap.ExitStarted.Wait(10000));
            throw new InvalidOperationException("failed");
        }

        [OverlapExit, OverlapException]
        public async Task<int> FailDuringOnExitWithResult()
        {
            await Task.Run(() => AsyncOverlap.ExitStarted.Wait(10000));
            throw new InvalidOperationException("failed");
        }

        [FailedFlag]
        public async Task FailBeforeAwait() => throw new InvalidOperationException("failed");
    }
}
