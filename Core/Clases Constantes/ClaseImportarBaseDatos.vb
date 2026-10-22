
Namespace Core
    ''' <summary>
    ''' Todas las tablas a sincronizar estan aqui. Agrega las tablas para que los demas metodos lo reconozcan.
    ''' </summary>
    Public NotInheritable Class ClaseImportarBaseDatos
        Public Const MaProductos As String = "MA_PRODUCTOS"



        Public Shared ReadOnly Property TodasLasTablas As List(Of String)
            Get
                Return New List(Of String) From {
                    MaProductos}
            End Get
        End Property

    End Class

End Namespace
