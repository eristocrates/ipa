(**
# Example

Let us change our traditional attitude to the construction of programs: Instead of imagining that our main task is to instruct a computer what to do, let us concentrate rather on explaining to human beings what we want a computer to do.
*)
(*** define: loads ***)

#load @"D:\https\com\github\eristocrates\ipa\slnx\Doxa\Aletheia\repl.fsx"

(*** define: opens ***)
open System

(*** define: consolew ***)
let consolew (text: string) = Console.Write text

(*** raw ***)
<blockquote>
    <p>A quotation about literate programming.</p>
</blockquote>
<p>Donald Knuth</p>

let consolewl (line: string) = Console.WriteLine line
(**
This is a test to include loads
*)
(*** include: loads ***)
