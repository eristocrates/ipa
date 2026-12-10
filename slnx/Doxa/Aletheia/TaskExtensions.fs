module Doxa.Aletheia.Extensions.Task

open Doxa.Aletheia

open System
open System.Linq
open System.Threading
open System.Threading.Tasks

open Spectre.Console

type Task with
    member this.await = this.GetAwaiter().GetResult()

let await (operation: Task<'OutputType>) : 'OutputType = operation.GetAwaiter().GetResult()

let awaitUnit (task: Task) = task.GetAwaiter().GetResult()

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


type TrackedTask<'InputType> =
    { taskDescription: string
      taskItems: 'InputType seq }

module TrackedTask =
    let console =
        let taskDescriptionColumn = TaskDescriptionColumn()
        taskDescriptionColumn.Alignment <- Justify.Left

        AnsiConsole
            .Progress()
            .Columns(
                [|

                   RemainingTimeColumn() :> ProgressColumn
                   ProgressBarColumn() :> ProgressColumn
                   PercentageColumn() :> ProgressColumn
                   ElapsedTimeColumn() :> ProgressColumn
                   taskDescriptionColumn :> ProgressColumn


                   |]
            )

    let inline progress<'OutputType>

        (progressFunction: ProgressContext -> 'OutputType seq)
        (cancellationToken: CancellationToken)

        =

        Task.Run(
            Func<'OutputType seq>(fun () -> console.Start(Func<ProgressContext, 'OutputType seq> progressFunction)),
            cancellationToken
        )


    let inline inContext
        (context: ProgressContext)
        (before: ProgressTask option)
        (operation: ProgressTask -> 'InputType -> 'OutputType)
        (trackedTask: TrackedTask<'InputType>)
        : 'OutputType seq =

        let maxValue = float (max 1 (trackedTask.taskItems.Count()))

        let progressTask =
            match before with
            | None -> context.AddTask(trackedTask.taskDescription, maxValue = maxValue)
            | Some referenceTask ->
                context.AddTaskBefore(trackedTask.taskDescription, referenceTask, maxValue = maxValue)

        try
            let results =
                trackedTask.taskItems
                |> Seq.map (fun item ->
                    let result = operation progressTask item
                    progressTask.Increment(1.0)
                    result)
                |> Seq.toArray

            if trackedTask.taskItems.Count() = 0 then
                progressTask.Value <- progressTask.MaxValue

            results
        finally
            progressTask.StopTask()
