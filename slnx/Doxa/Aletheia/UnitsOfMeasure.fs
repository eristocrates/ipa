module Doxa.Aletheia.UnitsOfMeasure

module Unsafe =

    let inline cast<'From, 'To> (value: 'From) : 'To =
#if !FABLE_COMPILER
        (# "" value : 'To #)
#else
        unbox<'To> value
#endif


[<MeasureAnnotatedAbbreviation>]
type string<[<Measure>] 'Measure> = string

[<MeasureAnnotatedAbbreviation>]
type bytearray<[<Measure>] 'Measure> = byte array

type UMX =
    static member inline tag<[<Measure>] 'Measure>(value: string) : string<'Measure> = Unsafe.cast value
    static member inline untag<[<Measure>] 'Measure>(value: string<'Measure>) : string = Unsafe.cast value

    static member inline cast<[<Measure>] 'From, [<Measure>] 'To>(literal: string<'From>) : string<'To> =
        Unsafe.cast literal



    static member inline untag<[<Measure>] 'Measure>(value: bytearray<'Measure>) : byte[] = Unsafe.cast value

    static member inline untag<[<Measure>] 'Measure>(value: uint64<'Measure>) : uint64 = Unsafe.cast value


    static member inline cast<[<Measure>] 'From, [<Measure>] 'To>(value: uint64<'From>) : uint64<'To> =
        Unsafe.cast value


[<Measure>]
type GraphemeCluster

[<Measure>]
type NonNegativeInteger
