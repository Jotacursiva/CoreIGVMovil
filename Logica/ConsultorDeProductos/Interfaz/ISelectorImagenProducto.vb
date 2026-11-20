Namespace Core




    Public Class ResultadoImagenSeleccionado
        Public Property ByteSql As Byte()
        Public Property RutaLocal As String

    End Class
    Public Interface ISelectorImagenProducto

        Function SeleccionarGaleria(CodigoProducto As String) As Task(Of ResultadoImagenSeleccionado)
        Function ObtenerRutaCacheSiExiste(CodigoProducto As String, VersionFoto As Integer) As String
        Function GuardarMiniaturaDesdeSqlAsync(CodigoProducto As String, VersionFoto As Integer, BytesJpegLimpios As Byte()) As Task(Of String)
        Sub LimpiarCacheProducto(CodigoProducto As String)

    End Interface


End Namespace
