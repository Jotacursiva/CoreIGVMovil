Imports System.Threading.Tasks

Namespace Core
    Public Interface IdialogService
        Event ProgresoActualizado As EventHandler(Of String)

        ' Las funciones ahora son asíncronas
        Function MostrarErrorAsync(Mensaje As String, Encabezado As String) As Task
        Function MostrarInformacionAsync(Mensaje As String, Encabezado As String) As Task
        Function ConfirmarAsync(Mensaje As String, Encabezado As String) As Task(Of Boolean)

        Sub MostrarProgreso(Mensaje As String)
    End Interface
End Namespace