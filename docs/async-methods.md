[Back to the README](../README.md)

# Async methods

Aspects work on `async` methods returning `Task`, `Task<T>`, `ValueTask`, `ValueTask<T>` and `void`, but the timing differs from synchronous methods (see [When the aspect methods are called](../README.md#when-the-aspect-methods-are-called)).

## When the aspect methods run

```csharp
[Log]
public async Task MethodAsync()
{
    Console.WriteLine("Entering original method");
    await OtherClass.DoSomeOtherWorkAsync();
    Console.WriteLine("Exiting original method");
}
```

1. `OnEntry` runs when `MethodAsync` is called, followed by "Entering original method" on the same thread.
2. `OnExit` runs when `MethodAsync` returns its `Task` to the caller, synchronously on the calling thread. This may be long before the awaited work has completed.
3. "Exiting original method" is written after the task of `DoSomeOtherWorkAsync` has completed, possibly on another thread.
4. `OnException` runs if the awaited work fails (a faulted task, an exception, or awaiting `null`), on the thread on which the exception occurred, possibly long after `OnExit`.

What follows from this:

- **`OnExit` is called whether or not `OnException` is called,** unlike for synchronous methods.
- **`OnException` can run before `OnExit`:** if the method throws before its first `await` that does not complete synchronously, the exception is handled while the method is still running.
- **An exception thrown by `OnEntry` or `OnExit` itself** is thrown synchronously to the caller, it is not stored in the returned task.
- **The aspect is called once per call of the async method,** also if it is applied to the class or assembly. The compiler-generated state machine (its `MoveNext` method runs each time the method resumes after an `await`) is not woven, so `args.Method` is always the async method itself ([#66](https://github.com/vescon/MethodBoundaryAspect.Fody/issues/66)).

## Running code when the work has finished

Continue the returned task in `OnExit`:

```csharp
public override void OnExit(MethodExecutionArgs args)
{
    if (args.ReturnValue is Task task)
        task.ContinueWith(t => Console.WriteLine("finished"));
}
```

This is for `Task` and `Task<T>`, for `ValueTask` see [below](#valuetask).

Replacing the returned task changes the result the caller awaits, e.g. to turn a failure into a fallback value:

```csharp
public sealed class HandleExceptionAttribute : OnMethodBoundaryAspect
{
    public override void OnExit(MethodExecutionArgs args)
    {
        if (args.ReturnValue is Task<string> task)
        {
            args.ReturnValue = task.ContinueWith(t =>
                t.IsFaulted
                    ? "An error happened: " + t.Exception.InnerException.Message
                    : t.Result);
        }
    }
}

[HandleException]
public static async Task<string> Process()
{
    await Task.Delay(10);
    throw new Exception("Bad data");
}

// await Process() returns "An error happened: Bad data"
```

### ValueTask

A `ValueTask` or `ValueTask<T>` is not a `Task`, so `args.ReturnValue is Task` is `false` for it. It may also be awaited only once: convert it to a `Task` and return a new `ValueTask` for that task to the caller.

```csharp
public sealed class FinishedAttribute : OnMethodBoundaryAspect
{
    public override void OnExit(MethodExecutionArgs args)
    {
        switch (args.ReturnValue)
        {
            // also Task<T>
            case Task task:
                Continue(task);
                break;
            case ValueTask valueTask:
                var work = valueTask.AsTask();
                Continue(work);
                args.ReturnValue = new ValueTask(work);
                break;
            // one case for each result type
            case ValueTask<int> valueTaskOfInt:
                var workOfInt = valueTaskOfInt.AsTask();
                Continue(workOfInt);
                args.ReturnValue = new ValueTask<int>(workOfInt);
                break;
        }
    }

    private static void Continue(Task task) =>
        task.ContinueWith(t => Console.WriteLine("finished: " + t.Status));
}
```

## The MethodExecutionTag in OnException

If `OnException` should only handle exceptions thrown after the method returned its task, track it with the `MethodExecutionTag`:

```csharp
public sealed class LogAttribute : OnMethodBoundaryAspect
{
    public override void OnEntry(MethodExecutionArgs args)
    {
        Console.WriteLine("On entry");
        args.MethodExecutionTag = false;
    }

    public override void OnExit(MethodExecutionArgs args)
    {
        Console.WriteLine("On exit");
        args.MethodExecutionTag = true;
    }

    public override void OnException(MethodExecutionArgs args)
    {
        if ((bool)args.MethodExecutionTag)
            return;

        Console.WriteLine("On exception");
    }
}
```

With several aspects each aspect has its own tag, the value set in `OnExit` is seen in `OnException`.

## The args of OnException

`OnExit` runs on the calling thread while the method returns its task, `OnException` runs in the state machine, possibly on another thread. If the work fails right around the first `await`, both run at the same time. Therefore `OnException` gets its own `MethodExecutionArgs` instance with the same values:

- What it changes there (e.g. `ReturnValue`) does not disturb a running `OnExit`.
- If the method fails before its first `await`, `OnException` runs before `OnExit`. `OnExit` sees the exception in `args.Exception` then, and with a single aspect also a tag set in `OnException`.
- The instances are different objects: don't use `args` as a key to find the data of a call, use the `MethodExecutionTag`.
- An **object** in the tag is still shared by both. If `OnExit` and `OnException` change it, it has to be thread safe.

## FlowBehavior in async methods

**`FlowBehavior.Return` in `OnEntry`** skips the method body:

- `args.ReturnValue` is what the method returns, so it has to be a task, e.g. `args.ReturnValue = Task.FromResult(42);` (or `new ValueTask<int>(42)` for a method returning `ValueTask<int>`).
- If no aspect sets it, the method returns a completed task (with the default value as result for `Task<T>`).

**`FlowBehavior.Continue` in `OnException`** swallows the exception, the returned task completes successfully:

- `args.ReturnValue` is the result of the task (the value, not a task), e.g. `args.ReturnValue = 0;` for a `Task<int>`. If no aspect sets it, the result is the default value.
- For `Task<T>` and `ValueTask<T>`, `args.ReturnValue` is set to `null` before `OnException` is called: the task returned to the caller (which `OnExit` got) is never the result.
- For `Task`, `ValueTask` and `void` methods `args.ReturnValue` is not changed and still holds the returned task (or `null` if the method had not returned it yet).

**An exception thrown in `OnException`** (e.g. to wrap the original exception) faults the returned task with that exception, like it is thrown to the caller of a synchronous method. The `OnException` of the remaining aspects is not called.

## Task-like types with their own async method builder

`OnException` is woven into the catch block of the compiler-generated state machine, which completes the async method builder of the compiler (`AsyncTaskMethodBuilder`, `AsyncValueTaskMethodBuilder`, `AsyncVoidMethodBuilder`, `PoolingAsyncValueTaskMethodBuilder`, ...). For a method returning a task-like type with its own builder (e.g. `UniTask`):

- **Aspects with `OnEntry` and `OnExit` only are woven.**
- **With an aspect that has `OnException` the method is not changed at all,** and a build warning is written ("... is not woven"). `[DisableWeaving]` on the method removes the warning.
- **A task-like type implemented as a class has no default value other than `null`:** if an aspect skips the method body or swallows an exception without setting `args.ReturnValue`, the method returns `null`.

## Runtime-async methods (.NET 11)

With `<Features>runtime-async=on</Features>` the C# compiler emits `async` methods without a state machine, the runtime handles the `await`. The weaver cannot weave these methods yet: it leaves them as they are and writes a build warning (`Method '...' is not woven: ...`). All other methods are woven as usual. Options:

- **Do not enable `runtime-async` in the projects that use aspects.** Their `async` methods are woven as described above.
- **Apply the aspect to a method that is not `async`** and returns the task of an `async` method:

  ```csharp
  [Log]
  public Task<int> LoadAsync() => LoadCoreAsync();   // not async, woven like a synchronous method

  private async Task<int> LoadCoreAsync() { /* ... */ }
  ```

  `OnEntry` and `OnExit` work like for an async method (`OnExit` when the task is returned, `args.ReturnValue` is the task). `OnException` is not called for a failure of the asynchronous work, because the wrapper only returns the task. To react to it, [continue the task](#running-code-when-the-work-has-finished) in `OnExit`.
- **Remove the warning** with [`[DisableWeaving]`](../README.md#excluding-methods-disableweaving) on the method, if it does not need an aspect.

Weaving runtime-async methods is planned for version 4, see the [CHANGELOG](../CHANGELOG.md#planned-for-version-4).
