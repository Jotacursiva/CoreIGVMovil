Namespace Core

    Public NotInheritable Class OpcionesApk

        Private Sub New()
        End Sub

        Public Const VersionActualApk As Integer = 100

        Public Const PlataformaTodas As String = "TODAS"
        Public Const PlataformaAndroid As String = "ANDROID"
        Public Const PlataformaWindows As String = "WINDOWS"

        Public Const PantallaConsultorProductos As String = "pantalla.consultor.producto"
        Public Const PantallaInventario As String = "pantalla.inventario"

        Public Const AccionConsultorVerExistencia As String = "accion.consultor.ver_existencia"
        Public Const AccionConsultorVerUbicacion As String = "accion.consultor.ver_ubicacion"

        Public Const ClaveStorageIdDispositivo As String = "IGV_SEG_DEVICE_ID"
        Public Const ClaveStorageTokenHuella As String = "IGV_SEG_BIOMETRIC_TOKEN"
        Public Const ClaveStorageNombreHuella As String = "IGV_SEG_BIOMETRIC_NAME"
        Public Const ClaveStorageUltimoUsuario As String = "IGV_SEG_LAST_USER"
        Public Const ClaveStorageUsuarioHuella As String = "IGV_SEG_BIOMETRIC_USER"
        Public Const PantallaVenta As String = "pantalla.venta"
        Public Const AccionVentaCobrar As String = "accion.venta.cobrar"
        Public Const AccionVentaEditarPrecio As String = "accion.venta.editar_precio"

        Public Shared Function ObtenerPlataformaActual(Plataforma As IContextoPlataforma) As String
            If Plataforma Is Nothing Then
                Return PlataformaTodas
            End If

            If Plataforma.IsWindows Then
                Return PlataformaWindows
            End If

            If Plataforma.IsAndroid Then
                Return PlataformaAndroid
            End If

            Return PlataformaTodas
        End Function

    End Class

End Namespace