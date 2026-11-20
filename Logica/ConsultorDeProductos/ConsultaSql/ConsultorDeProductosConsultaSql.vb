
Imports System.Threading
Imports CoreIGVMovil.Core
Imports Dapper
Imports Microsoft.Data.SqlClient
Imports CoreIGVMovil.ConsultorDeProductosModels
Imports System.Data

Public Class ConsultorDeProductosConsultaSql
    Inherits ConsultaSqlBase
    Implements IConsultorDeProductosConsultaSql

    ''' <summary>
    ''' Busca el producto en la base de datos y entrega todo lo que se necesita para que se pueda trabajar.
    ''' </summary>
    ''' <param name="Conn"></param>
    ''' <param name="Transaccion"></param>
    ''' <param name="Datos"></param>
    ''' <param name="Cts"></param>
    ''' <returns></returns>
    Public Function ConsultaBuscarCodigo(Conn As SqlConnection,
                                              Transaccion As SqlTransaction,
                                              Datos As DatosBusquedaProducto,
                                              Cts As CancellationToken) As Task(Of ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto))) Implements IConsultorDeProductosConsultaSql.ConsultaBuscarCodigo



        Return EjecutarConsultaAsync(Of IEnumerable(Of ResultadoBusquedaProducto))(Async Function()
                                                                                       Dim Consulta As String = "dbo.ConsultaBuscarCodigoGlobal"
                                                                                       Dim Comando = New CommandDefinition(Consulta, New With {Datos.TextoBusqueda}, Transaccion, commandType:=CommandType.StoredProcedure, cancellationToken:=Cts)
                                                                                       Dim resultado = Await Conn.QueryAsync(Of ResultadoBusquedaProducto)(Comando).ConfigureAwait(False)

                                                                                       'Si no existe relacion, se notifica
                                                                                       If Not resultado.Any Then
                                                                                           Return ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto)).Fallo("Codigo no encontrado en el sistema.")
                                                                                       End If

                                                                                       Return ResultadoSql(Of IEnumerable(Of ResultadoBusquedaProducto)).Exito(resultado)

                                                                                   End Function)

    End Function

    Public Function ConsultaInsertarActualizarUbicacion(Conn As SqlConnection,
                                                        Transaccion As SqlTransaction,
                                                        Datos As DatosActualizarUbicacion,
                                                        Cts As CancellationToken) As Task(Of ResultadoSql) Implements IConsultorDeProductosConsultaSql.ConsultaInsertarActualizarUbicacion
        Return EjecutarConsultaAsync(Async Function()
                                         Dim Consulta As String = "dbo.ConsultaInsertarActualizarUbicacion"
                                         Dim Comando = New CommandDefinition(Consulta, Datos, Transaccion, commandType:=CommandType.StoredProcedure, cancellationToken:=Cts)
                                         Dim resultado = Await Conn.ExecuteAsync(Comando).ConfigureAwait(False)
                                         'si no existe actualizacion, entonces se notifica
                                         If resultado <= 0 Then
                                             Return ResultadoSql.Fallo("No se actualizo los valores en la base de datos")
                                         Else
                                             Return ResultadoSql.Exito
                                         End If
                                     End Function)
    End Function

    Public Function ConsultaActualizarFotoProducto(Conn As SqlConnection,
                                                   Transaccion As SqlTransaction,
                                                   Datos As DatosGuardarFotoProducto,
                                                   Cts As CancellationToken) As Task(Of ResultadoSql) Implements IConsultorDeProductosConsultaSql.ConsultaActualizarFotoProducto

        Return EjecutarConsultaAsync(Async Function()
                                         Dim bytesLegacy As Byte() = ConvertidorImagenSql.PrepararParaSqlLegacy(Datos.FotoBytes)
                                         Dim Consulta As String = "UPDATE dbo.MA_PRODUCTOS SET c_FileImagen = @Foto WHERE C_CODIGO = @CodigoProducto"

                                         Using Comando As New SqlCommand(Consulta, Conn, Transaccion)
                                             Comando.CommandType = CommandType.Text
                                             Comando.CommandTimeout = 60

                                             Comando.Parameters.Add("@CodigoProducto", SqlDbType.NVarChar, 50).Value = Datos.CodigoProducto

                                             Dim paramFoto As New SqlParameter("@Foto", SqlDbType.Image, bytesLegacy.Length)
                                             paramFoto.Value = bytesLegacy
                                             Comando.Parameters.Add(paramFoto)

                                             Dim FilasAfectadas As Integer = Await Comando.ExecuteNonQueryAsync(Cts).ConfigureAwait(False)

                                             If FilasAfectadas = 0 Then
                                                 Return ResultadoSql.Fallo("No se encontró el producto en la base de datos para actualizar su fotografía.")
                                             End If

                                             Return ResultadoSql.Exito
                                         End Using
                                     End Function)
    End Function

    ' 2. DESCARGAR c_FileImagen DE UN PRODUCTO ESPECÍFICO
    Public Function ConsultaObtenerFotoProducto(Conn As SqlConnection,
                                                Transaccion As SqlTransaction,
                                                CodigoProducto As String,
                                                Cts As CancellationToken) As Task(Of ResultadoSql(Of Byte())) Implements IConsultorDeProductosConsultaSql.ConsultaObtenerFotoProducto

        Return EjecutarConsultaAsync(Of Byte())(Async Function()
                                                    Dim Consulta As String = "SELECT c_FileImagen FROM dbo.MA_PRODUCTOS WHERE C_CODIGO = @CodigoProducto"

                                                    Dim Parametros As New DynamicParameters()
                                                    Parametros.Add("@CodigoProducto", CodigoProducto, DbType.String, size:=50)

                                                    Dim Comando = New CommandDefinition(Consulta,
                                                                                        Parametros,
                                                                                        Transaccion,
                                                                                        commandType:=CommandType.Text,
                                                                                        cancellationToken:=Cts)

                                                    Dim bytesCrudos As Byte() = Await Conn.QueryFirstOrDefaultAsync(Of Byte())(Comando).ConfigureAwait(False)

                                                    If bytesCrudos Is Nothing OrElse bytesCrudos.Length = 0 Then
                                                        Return ResultadoSql(Of Byte()).Fallo("El producto no tiene fotografía registrada.")
                                                    End If

                                                    ' Normalizamos del formato UTF-16LE de escritorio a JPEG estándar para Android
                                                    Dim bytesJpegLimpios As Byte() = ConvertidorImagenSql.NormalizarDesdeSql(bytesCrudos)

                                                    Return ResultadoSql(Of Byte()).Exito(bytesJpegLimpios)
                                                End Function)
    End Function




End Class



