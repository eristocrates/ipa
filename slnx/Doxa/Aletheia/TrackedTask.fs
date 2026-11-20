module Doxa.Aletheia.TrackedTask

open System
open System.Threading
open System.Threading.Tasks
open Spectre.Console


type TrackedTask<'InputType> =
    { taskDescription: string
      taskItems: 'InputType seq }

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

let inline progress<'OutputType> (progressFunction: ProgressContext -> 'OutputType seq) =

    Task.Run(
        Func<'OutputType seq>(fun () -> console.Start(Func<ProgressContext, 'OutputType seq> progressFunction)),
        cancellationSource.Token
    )


let inline inContext
    (context: ProgressContext)
    (before: ProgressTask option)
    (operation: ProgressTask -> 'InputType -> 'OutputType)
    (trackedTask: TrackedTask<'InputType>)
    : 'OutputType seq =

    let maxValue = float (max 1 (trackedTask.taskItems.Count()))

    let progress =
        match before with
        | None -> context.AddTask(trackedTask.taskDescription, maxValue = maxValue)
        | Some referenceTask -> context.AddTaskBefore(trackedTask.taskDescription, referenceTask, maxValue = maxValue)

    try
        let results =
            trackedTask.taskItems
            |> Seq.map (fun item ->
                let result = operation progress item
                progress.Increment(1.0)
                result)
            |> Seq.toArray

        if trackedTask.taskItems.Count() = 0 then
            progress.Value <- progress.MaxValue

        results
    finally
        progress.StopTask()
