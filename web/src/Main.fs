module EverythingIs.Main

open Browser.Dom
open Feliz
open Fable.Core.JsInterop

importSideEffects "./styles.css"

let root = ReactDOM.createRoot (document.getElementById "root")
root.render (EverythingIs.App.App())
