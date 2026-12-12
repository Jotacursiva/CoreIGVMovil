Imports CoreIGVMovil.Core

Namespace InicioSesionModels

#Region "BLOQUE DE ENTRADA DE DATOS"

    Public Class RolUsuario
        Public Property IdRol As Integer
        Public Property Clave As String = String.Empty
        Public Property NombreRol As String = String.Empty
        Public Property NivelJerarquia As Integer
        Public Property EsPrincipal As Boolean
    End Class

    Public Class DatosLoginClave
        Public Property Usuario As String = String.Empty
        Public Property Clave As String = String.Empty
        Public Property VersionApp As Integer = OpcionesApk.VersionActualApk
        Public Property Plataforma As String = OpcionesApk.PlataformaTodas
        Public Property IdDispositivo As String = String.Empty
        Public Property NombreDispositivo As String = String.Empty
    End Class

    Public Class DatosLoginHuella
        Public Property TokenHash As Byte() = Array.Empty(Of Byte)()
        Public Property VersionApp As Integer = OpcionesApk.VersionActualApk
        Public Property Plataforma As String = OpcionesApk.PlataformaTodas
        Public Property IdDispositivo As String = String.Empty
        Public Property NombreDispositivo As String = String.Empty
    End Class

    Public Class DatosRegistrarHuella
        Public Property CodigoUsuario As String = String.Empty
        Public Property IdDispositivo As String = String.Empty
        Public Property NombreDispositivo As String = String.Empty
        Public Property TokenHash As Byte() = Array.Empty(Of Byte)()
        Public Property DiasVigencia As Integer = 30
    End Class

    Public Class DatosAuditoriaAcceso
        Public Property CodigoUsuario As String
        Public Property UsuarioIntentado As String = String.Empty
        Public Property Metodo As String = String.Empty
        Public Property Resultado As String = String.Empty
        Public Property IdDispositivo As String = String.Empty
        Public Property NombreDispositivo As String = String.Empty
    End Class

#End Region

#Region "BLOQUE DE RESPUESTA DE DATOS"

    Public Class UsuarioLoginDb
        Public Property CodigoUsuario As String = String.Empty
        Public Property LoginUsuario As String = String.Empty
        Public Property NombreCompleto As String = String.Empty
        Public Property ClaveErp As String = String.Empty
        Public Property Localidad As String = String.Empty
        Public Property IsActivoErp As Boolean
        Public Property TienePerfilApk As Boolean
        Public Property IsActivoApk As Boolean
        Public Property IsHuellaActiva As Boolean
        Public Property IsSuperUsuario As Boolean
        Public Property IsAccesoTodosDepositos As Boolean
        Public Property VersionPermisos As Integer
        Public Property IdSesionHuella As Long?
        Public Property IdRol As Integer?
        Public Property ClaveRol As String = String.Empty
        Public Property NombreRol As String = String.Empty
        Public Property NivelJerarquiaRol As Integer
        Public Property ClaveOpcionInicial As String = String.Empty
        Public Property RutaInicialApp As String = String.Empty
        Public Property TieneOpcionesEnOtraPlataforma As Boolean
        Public Property RequiereBaseLocal As Boolean
        Public Property RequiereAperturaCaja As Boolean

    End Class

    Public Class ResultadoLoginPaquete
        Public Property Usuario As UsuarioLoginDb
        Public Property Opciones As List(Of OpcionMenu) = New List(Of OpcionMenu)
        Public Property Depositos As List(Of String) = New List(Of String)
        Public Property RolUsuario As List(Of RolUsuario) = New List(Of RolUsuario)
    End Class

#End Region

End Namespace