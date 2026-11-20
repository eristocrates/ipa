#time on
fsi.PrintLength <- 10
fsi.PrintSize <- 1000
fsi.ShowDeclarationValues <- true

// For more information see https://aka.ms/fsharp-console-apps


open System
open System.Threading
open System.Threading.Tasks

#r "nuget: Spectre.Console"

open Spectre.Console


let ProgressTracker =
    AnsiConsole
        .Progress()
        .Columns(
            [| TaskDescriptionColumn() :> ProgressColumn
               ProgressBarColumn() :> ProgressColumn
               PercentageColumn() :> ProgressColumn
               ElapsedTimeColumn() :> ProgressColumn
               RemainingTimeColumn() :> ProgressColumn |]
        )

let cancellationSource = new CancellationTokenSource()

type TrackedTask =
    { description: string
      count: int
      cancellationToken: CancellationToken }

let trackTaskProgress<'OutputType>
    (trackedTask: TrackedTask)
    (work: TrackedTask -> ProgressTask -> 'OutputType)
    : Task<'OutputType> =

    Task.Run(
        Func<'OutputType>(fun () ->
            ProgressTracker.Start<'OutputType>(
                Func<ProgressContext, 'OutputType>(fun context ->

                    let progress =
                        context.AddTask(trackedTask.description, maxValue = float trackedTask.count)

                    work trackedTask progress)
            )),
        trackedTask.cancellationToken
    )
