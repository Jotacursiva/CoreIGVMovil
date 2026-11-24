Imports Microsoft.Data.SqlClient

Namespace Core
    Public Enum TipoBaseDatos
        Local
        Principal
        Stellar
        Canasto
    End Enum
    Public Class FabricaConexiones
        Implements IFabricaConexion
        Private ReadOnly _cadenaConexion As ICadenaConexion

        Public Sub New(CadenaConexion As ICadenaConexion)
            _cadenaConexion = CadenaConexion
        End Sub

        Private Function IFabricaConexion_CrearConexion(Tipo As TipoBaseDatos) As SqlConnection Implements IFabricaConexion.CrearConexion
            Select Case Tipo
                Case TipoBaseDatos.Local
                    Return New SqlConnection(_cadenaConexion.CadenaConexion)
                Case TipoBaseDatos.Principal
                    Return New SqlConnection(_cadenaConexion.CadenaConexionPrincipal)
                Case TipoBaseDatos.Stellar
                    Return New SqlConnection(_cadenaConexion.CadenaConexionStellar)
                Case TipoBaseDatos.Canasto
                    Return New SqlConnection(_cadenaConexion.CadenaConexionCanasto)
                Case Else
                    Throw New ArgumentException("El tipo de base de datos solicitado no existe.")
            End Select
        End Function
    End Class

End Namespace
