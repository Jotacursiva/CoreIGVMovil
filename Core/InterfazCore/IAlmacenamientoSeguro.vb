

Namespace Core



    Public Interface IAlmacenamientoSeguro

        Function ObtenerAsync(Clave As String) As Task(Of String)

        Function GuardarAsync(Clave As String, Valor As String) As Task

        Sub Eliminar(Clave As String)

        Function ObtenerGenerarIdDispositivoAsync() As Task(Of String)

        Function ObtenerNombreDispositivo() As String



    End Interface



End Namespace

