#r "fsproj: ./Aletheia.fsproj"
#time on
fsi.PrintLength <- 3
fsi.PrintWidth <- 250
fsi.PrintSize <- 2000
fsi.ShowDeclarationValues <- true
fsi.ShowProperties <- true

open System
open System.IO
open System.Runtime.InteropServices

let rocksDbAssemblyDirectory =
    typeof<RocksDbSharp.RocksDb>.Assembly.Location |> Path.GetDirectoryName

let rocksDbNativeLibraryPath =
    Path.GetFullPath(Path.Combine(rocksDbAssemblyDirectory, "..", "..", "runtimes", "win-x64", "native", "rocksdb.dll"))

if not (File.Exists rocksDbNativeLibraryPath) then
    failwithf "Native RocksDB library not found: %s" rocksDbNativeLibraryPath

let rocksDbNativeLibraryHandle = NativeLibrary.Load(rocksDbNativeLibraryPath)

RocksDbSharp.Native.Instance |> ignore

printfn "Loaded RocksDB: %s" NativeImport.Auto.LoadedPath
