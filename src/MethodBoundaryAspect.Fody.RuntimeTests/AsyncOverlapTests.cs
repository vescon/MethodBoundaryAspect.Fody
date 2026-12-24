using System;
using System.Threading.Tasks;
using AwesomeAssertions;
using MethodBoundaryAspect.Fody.RuntimeTests.Aspects;
using MethodBoundaryAspect.Fody.RuntimeTests.Targets;
using Xunit;

namespace MethodBoundaryAspect.Fody.RuntimeTests
{
    /// <summary>
    /// The work of an async method can fail on another thread while OnExit is still running. Both shared one
    /// MethodExecutionArgs: the aspects saw the tag of another aspect (or null) and no ReturnValue.
    /// </summary>
    [Collection(nameof(AsyncOverlap))]
    public class AsyncOverlapTests
    {
        private readonly AsyncOverlapMethods _target = new AsyncOverlapMethods();

        public AsyncOverlapTests()
        {
            AsyncOverlap.Reset();
        }

        [Fact]
        public async Task OnExceptionShouldNotChangeTheArgsOfARunningOnExit()
        {
            await Verify(() => _target.FailDuringOnExit());
        }

        [Fact]
        public async Task OnExceptionShouldNotChangeTheArgsOfARunningOnExitOfAMethodWithResult()
        {
            await Verify(() => _target.FailDuringOnExitWithResult());
        }

        [Fact]
        public async Task OnExitShouldSeeTheTagAndTheExceptionOfAnOnExceptionWhichRanBefore()
        {
            Func<Task> action = () => _target.FailBeforeAwait();
            await action.Should().ThrowAsync<InvalidOperationException>();

            FailedFlagAttribute.TagInOnExit.Should().Be("failed");
            FailedFlagAttribute.ExceptionInOnExit.Should().BeOfType<InvalidOperationException>();
        }

        private static async Task Verify(Func<Task> call)
        {
            // on a thread pool thread: the continuation must not need the thread blocked in OnExit
            Task task = null;
            await Task.Run(() => { task = call(); });
            Func<Task> action = () => task;
            await action.Should().ThrowAsync<InvalidOperationException>();

            AsyncOverlap.TagInOnException.Should().Be("exception");
            AsyncOverlap.TagInOnExit.Should().Be("exit");
            AsyncOverlap.ReturnValueInOnExit.Should().BeSameAs(task);
        }
    }
}
