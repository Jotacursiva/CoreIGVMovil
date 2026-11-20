
Imports Microsoft.Data.SqlClient
Imports Microsoft.Extensions.Options
Imports CoreIGVMovil.Core.ConfiguracionJSONModels



Namespace Core

    Public Class CadenaConexion
        Implements ICadenaConexion

        Private ReadOnly _encriptarSql As IEncriptacionSql
        Private ReadOnly _conexionLocal As IOptionsMonitor(Of DatosConexionLocalOpciones)
        Private ReadOnly _conexionPrincipal As IOptionsMonitor(Of DatosConexionPrincipalOpciones)
        Private ReadOnly _conexionStellar As IOptionsMonitor(Of DatosConexionStellarOpciones)


        Public Sub New(ConexionLocal As IOptionsMonitor(Of DatosConexionLocalOpciones),
                       ConexionPrincipal As IOptionsMonitor(Of DatosConexionPrincipalOpciones),
                       ConexionStellar As IOptionsMonitor(Of DatosConexionStellarOpciones),
                       EncriptarSql As IEncriptacionSql)
            _encriptarSql = EncriptarSql
            _conexionLocal = ConexionLocal
            _conexionPrincipal = ConexionPrincipal
            _conexionStellar = ConexionStellar
        End Sub

        Public ReadOnly Property CadenaConexion As String Implements ICadenaConexion.CadenaConexion
            Get
                Dim ConfiLocal = _conexionLocal.CurrentValue
                Dim SqlBuilder As New SqlConnectionStringBuilder With {
                    .DataSource = ConfiLocal.Servidor,
                    .InitialCatalog = ConfiLocal.BaseDatos,
                    .UserID = ConfiLocal.Usuario,
                    .Password = _encriptarSql.DesencriptarTexto(ConfiLocal.Contraseña),
                    .TrustServerCertificate = True,
                    .CommandTimeout = 5, .Encrypt = False,
                    .Pooling = False,
                    .PacketSize = 4096
                }
                Return SqlBuilder.ConnectionString
            End Get
        End Property

        Public ReadOnly Property CadenaConexionPrincipal As String Implements ICadenaConexion.CadenaConexionPrincipal
            Get
                Dim ConfiPrincipal = _conexionPrincipal.CurrentValue
                Dim sqlbuilderPrincipal As New SqlConnectionStringBuilder With {
                    .DataSource = ConfiPrincipal.Servidor,
                    .InitialCatalog = ConfiPrincipal.BaseDatos,
                    .UserID = ConfiPrincipal.Usuario,
                    .Password = _encriptarSql.DesencriptarTexto(ConfiPrincipal.Contraseña),
                    .TrustServerCertificate = True,
                    .CommandTimeout = 5,
                    .Encrypt = False,
                    .Pooling = False,
                    .PacketSize = 4096
                    }
                Return sqlbuilderPrincipal.ConnectionString
            End Get
        End Property

        Public ReadOnly Property CadenaConexionStellar As String Implements ICadenaConexion.CadenaConexionStellar
            Get
                Dim ConfiStellar = _conexionStellar.CurrentValue
                Dim sqlbuilderStellar As New SqlConnectionStringBuilder With {
                    .DataSource = ConfiStellar.Servidor,
                    .InitialCatalog = ConfiStellar.BaseDatos,
                    .UserID = ConfiStellar.Usuario,
                    .Password = _encriptarSql.DesencriptarTexto(ConfiStellar.Contraseña),
                    .TrustServerCertificate = True,
                    .CommandTimeout = 5, .Encrypt = False,
                    .Pooling = False,
                    .PacketSize = 4096
                }
                Return sqlbuilderStellar.ConnectionString
            End Get
        End Property
    End Class

End Namespace
