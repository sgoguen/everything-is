open System.Xml.Linq

// Read EverythingIsFS.fsproj as an XML file
let text = System.IO.File.ReadAllText("src/EverythingIsFS/EverythingIsFS.fsproj")

// Convert it to XML
let xml = System.Xml.Linq.XDocument.Parse(text)

// Find all <Compile> elements and get their Include attributes
let compileFiles =
    xml.Descendants()
    |> Seq.filter (fun e -> e.Name.LocalName = "Compile")
    |> Seq.map (fun e -> e.Attribute(XName.Get "Include").Value)
    |> Seq.toList

// Read each file and concatenate their contents
let sb = System.Text.StringBuilder()
for file in compileFiles do
    let filePath = System.IO.Path.Combine("src/EverythingIsFS", file)
    let fileContent = System.IO.File.ReadAllText(filePath)
    sb.AppendLine("\n\n// ---- " + file + " ----") |> ignore
    sb.AppendLine(fileContent) |> ignore

// Write the concatenated contents to AutoCountable.fsx
let outputPath = "src/EverythingIsFS/EverythingIsFS_Combined.fsx"
System.IO.File.WriteAllText(outputPath, sb.ToString())