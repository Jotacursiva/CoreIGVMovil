Imports System.Data
Imports System.Threading
Imports CoreIGVMovil.AperturaCajaModels
Imports Dapper
Imports Microsoft.Data.SqlClient

Namespace Core

    Public Class AperturaCajaConsultaSql
        Inherits ConsultaSqlBase
        Implements IAperturaCajaConsultaSql

        Public Function ConsultaObtenerCajaAbiertaPorEquipoAsync(Conn As SqlConnection,
                                                                 Transaccion As SqlTransaction,
                                                                 IdDispositivo As String,
                                                                 Cts As CancellationToken) As Task(Of ResultadoSql(Of CajaAbiertaDb)) Implements IAperturaCajaConsultaSql.ConsultaObtenerCajaAbiertaPorEquipoAsync
            Return EjecutarConsultaAsync(Of CajaAbiertaDb)(Async Function()
                                                               Dim sugerenciaBloqueo As String = If(Transaccion IsNot Nothing,
                                                                                                    "WITH (UPDLOCK, HOLDLOCK)",
                                                                                                    "WITH (NOLOCK)")

                                                               Dim consulta As String = $"SELECT TOP 1
                                                                   IdApertura,
                                                                   NumeroCajaVendedor,
                                                                   RTRIM(ISNULL(CodigoCajaFormateado, '')) AS CodigoCajaFormateado,
                                                                   RTRIM(IdDispositivo) AS IdDispositivo,
                                                                   RTRIM(NombreEquipo) AS NombreEquipo,
                                                                   RTRIM(CodigoUsuario) AS CodigoUsuario,
                                                                   RTRIM(LoginUsuario) AS LoginUsuario,
                                                                   RTRIM(NombreUsuario) AS NombreUsuario,
                                                                   RTRIM(ISNULL(Localidad, '')) AS Localidad,
                                                                   RTRIM(Estado) AS Estado,
                                                                   MontoInicial,
                                                                   RTRIM(ISNULL(Observacion, '')) AS Observacion,
                                                                   FechaApertura
                                                               FROM [VENTAS].[dbo].[CAJ_APERTURA_CAJA] {sugerenciaBloqueo}
                                                               WHERE IdDispositivo COLLATE DATABASE_DEFAULT = @IdDispositivo COLLATE DATABASE_DEFAULT
                                                                 AND Estado = 'ABIERTA'
                                                               ORDER BY IdApertura DESC;"

                                                               Dim parametros As New DynamicParameters()
                                                               parametros.Add("@IdDispositivo", IdDispositivo.Trim(), DbType.AnsiString, size:=100)

                                                               Dim comando As New CommandDefinition(
                                                                   consulta,
                                                                   parametros,
                                                                   Transaccion,
                                                                   commandType:=CommandType.Text,
                                                                   cancellationToken:=Cts)

                                                               Dim caja = Await Conn.QueryFirstOrDefaultAsync(Of CajaAbiertaDb)(comando).ConfigureAwait(False)
                                                               Return ResultadoSql(Of CajaAbiertaDb).Exito(caja)
                                                           End Function)
        End Function

        Public Function ConsultaRegistrarAperturaCajaAsync(Conn As SqlConnection,
                                                           Transaccion As SqlTransaction,
                                                           Datos As DatosAperturaCaja,
                                                           Cts As CancellationToken) As Task(Of ResultadoSql(Of CajaAbiertaDb)) Implements IAperturaCajaConsultaSql.ConsultaRegistrarAperturaCajaAsync
            Return EjecutarConsultaAsync(Of CajaAbiertaDb)(Async Function()
                                                               Dim consulta As String = "INSERT INTO [VENTAS].[dbo].[CAJ_APERTURA_CAJA] (
                                                                   NumeroCajaVendedor,
                                                                   CodigoCajaFormateado,
                                                                   IdDispositivo,
                                                                   NombreEquipo,
                                                                   CodigoUsuario,
                                                                   LoginUsuario,
                                                                   NombreUsuario,
                                                                   Localidad,
                                                                   Estado,
                                                                   MontoInicial,
                                                                   Observacion,
                                                                   FechaApertura
                                                               )
                                                               OUTPUT
                                                                   INSERTED.IdApertura,
                                                                   INSERTED.NumeroCajaVendedor,
                                                                   RTRIM(ISNULL(INSERTED.CodigoCajaFormateado, '')) AS CodigoCajaFormateado,
                                                                   RTRIM(INSERTED.IdDispositivo) AS IdDispositivo,
                                                                   RTRIM(INSERTED.NombreEquipo) AS NombreEquipo,
                                                                   RTRIM(INSERTED.CodigoUsuario) AS CodigoUsuario,
                                                                   RTRIM(INSERTED.LoginUsuario) AS LoginUsuario,
                                                                   RTRIM(INSERTED.NombreUsuario) AS NombreUsuario,
                                                                   RTRIM(ISNULL(INSERTED.Localidad, '')) AS Localidad,
                                                                   RTRIM(INSERTED.Estado) AS Estado,
                                                                   INSERTED.MontoInicial,
                                                                   RTRIM(ISNULL(INSERTED.Observacion, '')) AS Observacion,
                                                                   INSERTED.FechaApertura
                                                               VALUES (
                                                                   @NumeroCajaVendedor,
                                                                   @CodigoCajaFormateado,
                                                                   @IdDispositivo,
                                                                   @NombreEquipo,
                                                                   @CodigoUsuario,
                                                                   @LoginUsuario,
                                                                   @NombreUsuario,
                                                                   @Localidad,
                                                                   'ABIERTA',
                                                                   @MontoInicial,
                                                                   @Observacion,
                                                                   SYSDATETIME()
                                                               );"

                                                               Dim localidadParam As Object = If(String.IsNullOrWhiteSpace(Datos.Localidad),
                                                                                                 CObj(DBNull.Value),
                                                                                                 CObj(Datos.Localidad.Trim()))
                                                               Dim observacionParam As Object = If(String.IsNullOrWhiteSpace(Datos.Observacion),
                                                                                                   CObj(DBNull.Value),
                                                                                                   CObj(Datos.Observacion.Trim()))

                                                               Dim parametros As New DynamicParameters()
                                                               parametros.Add("@NumeroCajaVendedor", Datos.NumeroCajaVendedor, DbType.Int64)
                                                               parametros.Add("@CodigoCajaFormateado", Datos.CodigoCajaFormateado.Trim(), DbType.AnsiString, size:=50)
                                                               parametros.Add("@IdDispositivo", Datos.IdDispositivo.Trim(), DbType.AnsiString, size:=100)
                                                               parametros.Add("@NombreEquipo", Datos.NombreEquipo.Trim(), DbType.AnsiString, size:=120)
                                                               parametros.Add("@CodigoUsuario", Datos.CodigoUsuario.Trim(), DbType.AnsiString, size:=30)
                                                               parametros.Add("@LoginUsuario", Datos.LoginUsuario.Trim(), DbType.AnsiString, size:=60)
                                                               parametros.Add("@NombreUsuario", Datos.NombreUsuario.Trim(), DbType.AnsiString, size:=150)
                                                               parametros.Add("@Localidad", localidadParam, DbType.AnsiString, size:=50)
                                                               parametros.Add("@MontoInicial", Datos.MontoInicial, DbType.Decimal, precision:=18, scale:=2)
                                                               parametros.Add("@Observacion", observacionParam, DbType.AnsiString, size:=250)

                                                               Dim comando As New CommandDefinition(
                                                                   consulta,
                                                                   parametros,
                                                                   Transaccion,
                                                                   commandType:=CommandType.Text,
                                                                   cancellationToken:=Cts)

                                                               Dim nuevaCaja = Await Conn.QueryFirstOrDefaultAsync(Of CajaAbiertaDb)(comando).ConfigureAwait(False)
                                                               If nuevaCaja Is Nothing OrElse nuevaCaja.IdApertura <= 0 Then
                                                                   Return ResultadoSql(Of CajaAbiertaDb).Fallo("No se pudo registrar la apertura de caja en el servidor.")
                                                               End If

                                                               Return ResultadoSql(Of CajaAbiertaDb).Exito(nuevaCaja)
                                                           End Function)
        End Function

        Public Function ConsultaCerrarCajaAsync(Conn As SqlConnection,
                                                Transaccion As SqlTransaction,
                                                IdApertura As Long,
                                                CodigoUsuarioCierre As String,
                                                Cts As CancellationToken) As Task(Of ResultadoSql) Implements IAperturaCajaConsultaSql.ConsultaCerrarCajaAsync
            Return EjecutarConsultaAsync(Async Function()
                                             If IdApertura <= 0 Then
                                                 Return ResultadoSql.Fallo("El identificador de apertura de caja no es válido.")
                                             End If

                                             Dim consulta As String = "UPDATE [VENTAS].[dbo].[CAJ_APERTURA_CAJA]
                                                 SET Estado = 'CERRADA',
                                                     FechaCierre = SYSDATETIME(),
                                                     CodigoUsuarioCierre = @CodigoUsuarioCierre
                                                 WHERE IdApertura = @IdApertura
                                                   AND Estado = 'ABIERTA';"

                                             Dim parametros As New DynamicParameters()
                                             parametros.Add("@IdApertura", IdApertura, DbType.Int64)
                                             parametros.Add("@CodigoUsuarioCierre", CodigoUsuarioCierre.Trim(), DbType.AnsiString, size:=30)

                                             Dim comando As New CommandDefinition(
                                                 consulta,
                                                 parametros,
                                                 Transaccion,
                                                 commandType:=CommandType.Text,
                                                 cancellationToken:=Cts)

                                             Dim filas = Await Conn.ExecuteAsync(comando).ConfigureAwait(False)
                                             If filas < 1 Then
                                                 Return ResultadoSql.Fallo("No se encontró una caja abierta con ese identificador para cerrar.")
                                             End If

                                             Return ResultadoSql.Exito()
                                         End Function)
        End Function

    End Class

End Namespace