Imports System.Data
Imports System.Linq
Imports System.Threading
Imports CoreIGVMovil.MonedasModels
Imports Dapper
Imports Microsoft.Data.SqlClient

Namespace Core

    Public Class MonedaConsultaSql
        Inherits ConsultaSqlBase
        Implements IMonedaConsultaSql

        Public Function ConsultaObtenerConfiguracionActivaAsync(Conn As SqlConnection,
                                                                Transaccion As SqlTransaction,
                                                                Cts As CancellationToken) As Task(Of ResultadoSql(Of PaqueteConfiguracionMonedas)) Implements IMonedaConsultaSql.ConsultaObtenerConfiguracionActivaAsync
            Return EjecutarConsultaAsync(Of PaqueteConfiguracionMonedas)(Async Function()
                                                                             Dim consulta As String = "SELECT
                                                                                 RTRIM(CodigoMoneda) AS CodigoMoneda,
                                                                                 RTRIM(ISNULL(CodigoErp, '')) AS CodigoErp,
                                                                                 RTRIM(Descripcion) AS Descripcion,
                                                                                 RTRIM(Simbolo) AS Simbolo,
                                                                                 NumeroDecimales,
                                                                                 EsPrincipal,
                                                                                 FactorCambio,
                                                                                 OperacionHaciaPrincipal,
                                                                                 PermiteCredito,
                                                                                 OrdenVisual,
                                                                                 IsActivo,
                                                                                 FechaActualizacion
                                                                             FROM [VENTAS].[dbo].[MON_MONEDAS] WITH (NOLOCK)
                                                                             WHERE IsActivo = 1
                                                                             ORDER BY EsPrincipal DESC, OrdenVisual ASC, Descripcion ASC;

                                                                             SELECT
                                                                                 MP.IdMedioPago,
                                                                                 RTRIM(MP.ClaveMedio) AS ClaveMedio,
                                                                                 RTRIM(MP.Nombre) AS Nombre,
                                                                                 RTRIM(MP.CodigoMoneda) AS CodigoMoneda,
                                                                                 RTRIM(M.Simbolo) AS SimboloMoneda,
                                                                                 RTRIM(M.Descripcion) AS DescripcionMoneda,
                                                                                 M.FactorCambio,
                                                                                 M.OperacionHaciaPrincipal,
                                                                                 M.NumeroDecimales,
                                                                                 RTRIM(MP.Canal) AS Canal,
                                                                                 MP.AplicaVenta,
                                                                                 MP.AplicaAbono,
                                                                                 MP.AplicaDevolucion,
                                                                                 MP.AplicaVuelto,
                                                                                 MP.RequiereReferencia,
                                                                                 MP.OrdenVisual,
                                                                                 MP.IsActivo
                                                                             FROM [VENTAS].[dbo].[MON_MEDIOS_PAGO] AS MP WITH (NOLOCK)
                                                                             INNER JOIN [VENTAS].[dbo].[MON_MONEDAS] AS M WITH (NOLOCK)
                                                                                 ON M.CodigoMoneda = MP.CodigoMoneda
                                                                             WHERE MP.IsActivo = 1
                                                                               AND M.IsActivo = 1
                                                                             ORDER BY MP.OrdenVisual ASC, MP.Nombre ASC;

                                                                             SELECT
                                                                                 RTRIM(A.CodigoErp) AS CodigoErp,
                                                                                 RTRIM(A.CodigoMoneda) AS CodigoMoneda,
                                                                                 RTRIM(ISNULL(A.Descripcion, '')) AS Descripcion,
                                                                                 A.IsActivo
                                                                             FROM [VENTAS].[dbo].[MON_MONEDA_ALIAS_ERP] AS A WITH (NOLOCK)
                                                                             INNER JOIN [VENTAS].[dbo].[MON_MONEDAS] AS M WITH (NOLOCK)
                                                                                 ON M.CodigoMoneda = A.CodigoMoneda
                                                                             WHERE A.IsActivo = 1
                                                                               AND M.IsActivo = 1
                                                                             ORDER BY A.CodigoErp ASC;"

                                                                             Dim comando As New CommandDefinition(
                                                                                 consulta,
                                                                                 transaction:=Transaccion,
                                                                                 commandType:=CommandType.Text,
                                                                                 cancellationToken:=Cts)

                                                                             Using multi = Await Conn.QueryMultipleAsync(comando).ConfigureAwait(False)
                                                                                 Dim monedas = (Await multi.ReadAsync(Of MonedaDb)().ConfigureAwait(False)).ToList()
                                                                                 Dim medios = (Await multi.ReadAsync(Of MedioPagoDb)().ConfigureAwait(False)).ToList()
                                                                                 Dim aliasErp = (Await multi.ReadAsync(Of AliasMonedaErpDb)().ConfigureAwait(False)).ToList()
                                                                                 Dim principal = monedas.FirstOrDefault(Function(m) m.EsPrincipal)

                                                                                 If principal Is Nothing Then
                                                                                     Return ResultadoSql(Of PaqueteConfiguracionMonedas).Fallo("No existe una moneda principal activa configurada en el sistema.")
                                                                                 End If

                                                                                 Return ResultadoSql(Of PaqueteConfiguracionMonedas).Exito(New PaqueteConfiguracionMonedas With {
                                                                                     .MonedaPrincipal = principal,
                                                                                     .MonedasActivas = monedas,
                                                                                     .MediosPagoActivos = medios,
                                                                                     .AliasErpActivos = aliasErp
                                                                                 })
                                                                             End Using
                                                                         End Function)
        End Function

        Public Function ConsultaActualizarTasaAsync(Conn As SqlConnection,
                                                    Transaccion As SqlTransaction,
                                                    Datos As DatosActualizarTasa,
                                                    Cts As CancellationToken) As Task(Of ResultadoSql) Implements IMonedaConsultaSql.ConsultaActualizarTasaAsync
            Return EjecutarConsultaAsync(Async Function()
                                             If Transaccion Is Nothing Then
                                                 Return ResultadoSql.Fallo("La actualización de tasa requiere una transacción activa.")
                                             End If

                                             Dim consulta As String = "
                                                 DECLARE @MonedaNorm VARCHAR(15) = UPPER(LTRIM(RTRIM(@CodigoMoneda)));
                                                 DECLARE @OperacionNorm CHAR(1) = UPPER(LTRIM(RTRIM(@NuevaOperacion)));
                                                 DECLARE @EsPrincipal BIT = NULL;
                                                 DECLARE @FactorAnt DECIMAL(18, 6) = NULL;
                                                 DECLARE @OperacionAnt CHAR(1) = NULL;
                                                 DECLARE @PrincipalActual VARCHAR(15) = NULL;

                                                 SELECT @PrincipalActual = CodigoMoneda
                                                 FROM [VENTAS].[dbo].[MON_MONEDAS] WITH (UPDLOCK, HOLDLOCK)
                                                 WHERE EsPrincipal = 1;

                                                 SELECT
                                                     @EsPrincipal = EsPrincipal,
                                                     @FactorAnt = FactorCambio,
                                                     @OperacionAnt = OperacionHaciaPrincipal
                                                 FROM [VENTAS].[dbo].[MON_MONEDAS] WITH (UPDLOCK, HOLDLOCK)
                                                 WHERE CodigoMoneda COLLATE DATABASE_DEFAULT = @MonedaNorm COLLATE DATABASE_DEFAULT;

                                                 IF @EsPrincipal IS NULL
                                                 BEGIN
                                                     THROW 52001, 'La moneda indicada no existe.', 1;
                                                 END;

                                                 IF @EsPrincipal = 1
                                                 BEGIN
                                                     THROW 52002, 'La moneda principal siempre mantiene factor 1 y no se edita directamente.', 1;
                                                 END;

                                                 UPDATE [VENTAS].[dbo].[MON_MONEDAS]
                                                 SET FactorCambio = @NuevoFactor,
                                                     OperacionHaciaPrincipal = @OperacionNorm,
                                                     FechaActualizacion = SYSDATETIME()
                                                 WHERE CodigoMoneda COLLATE DATABASE_DEFAULT = @MonedaNorm COLLATE DATABASE_DEFAULT;

                                                 INSERT INTO [VENTAS].[dbo].[MON_HISTORIAL_TASA] (
                                                     CodigoMoneda,
                                                     CodigoMonedaPrincipal,
                                                     FactorAnterior,
                                                     OperacionAnterior,
                                                     FactorNuevo,
                                                     OperacionNueva,
                                                     CodigoUsuario,
                                                     Observacion,
                                                     FechaCambio
                                                 )
                                                 VALUES (
                                                     @MonedaNorm,
                                                     ISNULL(@PrincipalActual, @MonedaNorm),
                                                     @FactorAnt,
                                                     @OperacionAnt,
                                                     @NuevoFactor,
                                                     @OperacionNorm,
                                                     @CodigoUsuario,
                                                     @Observacion,
                                                     SYSDATETIME()
                                                 );"

                                             Dim obsParam As Object = If(String.IsNullOrWhiteSpace(Datos.Observacion),
                                                                         CObj(DBNull.Value),
                                                                         CObj(Datos.Observacion.Trim()))

                                             Dim parametros As New DynamicParameters()
                                             parametros.Add("@CodigoMoneda", Datos.CodigoMoneda.Trim(), DbType.AnsiString, size:=15)
                                             parametros.Add("@NuevoFactor", Datos.NuevoFactorCambio, DbType.Decimal, precision:=18, scale:=6)
                                             parametros.Add("@NuevaOperacion", Datos.NuevaOperacionHaciaPrincipal.Trim().ToUpperInvariant(), DbType.AnsiStringFixedLength, size:=1)
                                             parametros.Add("@CodigoUsuario", Datos.CodigoUsuario.Trim(), DbType.AnsiString, size:=30)
                                             parametros.Add("@Observacion", obsParam, DbType.AnsiString, size:=200)

                                             Dim comando As New CommandDefinition(
                                                 consulta,
                                                 parametros,
                                                 Transaccion,
                                                 commandType:=CommandType.Text,
                                                 cancellationToken:=Cts)

                                             Await Conn.ExecuteAsync(comando).ConfigureAwait(False)
                                             Return ResultadoSql.Exito()
                                         End Function)
        End Function

        Public Function ConsultaCambiarMonedaPrincipalAsync(Conn As SqlConnection,
                                                            Transaccion As SqlTransaction,
                                                            Datos As DatosCambioMonedaPrincipal,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql) Implements IMonedaConsultaSql.ConsultaCambiarMonedaPrincipalAsync
            Return EjecutarConsultaAsync(Async Function()
                                             If Transaccion Is Nothing Then
                                                 Return ResultadoSql.Fallo("El cambio de moneda principal requiere una transacción activa.")
                                             End If

                                             Dim nuevaPrincipal As String = Datos.NuevaMonedaPrincipal.Trim().ToUpperInvariant()
                                             Dim usuario As String = Datos.CodigoUsuario.Trim()
                                             Dim observacion As Object = If(String.IsNullOrWhiteSpace(Datos.Observacion),
                                                                            CObj("Cambio de moneda principal"),
                                                                            CObj(Datos.Observacion.Trim()))

                                             Dim sqlSwitch As String = "
                                                 DECLARE @FactorAnt DECIMAL(18, 6) = NULL;
                                                 DECLARE @OperacionAnt CHAR(1) = NULL;

                                                 SELECT
                                                     @FactorAnt = FactorCambio,
                                                     @OperacionAnt = OperacionHaciaPrincipal
                                                 FROM [VENTAS].[dbo].[MON_MONEDAS] WITH (UPDLOCK, HOLDLOCK)
                                                 WHERE CodigoMoneda COLLATE DATABASE_DEFAULT = @NuevaPrincipal COLLATE DATABASE_DEFAULT
                                                   AND IsActivo = 1;

                                                 IF @FactorAnt IS NULL
                                                 BEGIN
                                                     THROW 52003, 'La nueva moneda principal no existe o se encuentra inactiva.', 1;
                                                 END;

                                                 UPDATE [VENTAS].[dbo].[MON_MONEDAS]
                                                 SET EsPrincipal = 0,
                                                     FechaActualizacion = SYSDATETIME()
                                                 WHERE EsPrincipal = 1;

                                                 UPDATE [VENTAS].[dbo].[MON_MONEDAS]
                                                 SET EsPrincipal = 1,
                                                     FactorCambio = 1,
                                                     OperacionHaciaPrincipal = 'M',
                                                     FechaActualizacion = SYSDATETIME()
                                                 WHERE CodigoMoneda COLLATE DATABASE_DEFAULT = @NuevaPrincipal COLLATE DATABASE_DEFAULT;

                                                 INSERT INTO [VENTAS].[dbo].[MON_HISTORIAL_TASA] (
                                                     CodigoMoneda,
                                                     CodigoMonedaPrincipal,
                                                     FactorAnterior,
                                                     OperacionAnterior,
                                                     FactorNuevo,
                                                     OperacionNueva,
                                                     CodigoUsuario,
                                                     Observacion,
                                                     FechaCambio
                                                 )
                                                 VALUES (
                                                     @NuevaPrincipal,
                                                     @NuevaPrincipal,
                                                     @FactorAnt,
                                                     @OperacionAnt,
                                                     1,
                                                     'M',
                                                     @CodigoUsuario,
                                                     @Observacion,
                                                     SYSDATETIME()
                                                 );"

                                             Dim paramsSwitch As New DynamicParameters()
                                             paramsSwitch.Add("@NuevaPrincipal", nuevaPrincipal, DbType.AnsiString, size:=15)
                                             paramsSwitch.Add("@CodigoUsuario", usuario, DbType.AnsiString, size:=30)
                                             paramsSwitch.Add("@Observacion", observacion, DbType.AnsiString, size:=200)

                                             Await Conn.ExecuteAsync(New CommandDefinition(
                                                 sqlSwitch,
                                                 paramsSwitch,
                                                 Transaccion,
                                                 commandType:=CommandType.Text,
                                                 cancellationToken:=Cts)).ConfigureAwait(False)

                                             If Datos.TasasRestantes IsNot Nothing Then
                                                 For Each tasa In Datos.TasasRestantes
                                                     If tasa Is Nothing OrElse String.IsNullOrWhiteSpace(tasa.CodigoMoneda) Then Continue For
                                                     If String.Equals(tasa.CodigoMoneda.Trim(), nuevaPrincipal, StringComparison.OrdinalIgnoreCase) Then Continue For

                                                     Dim resTasa = Await ConsultaActualizarTasaAsync(
                                                         Conn,
                                                         Transaccion,
                                                         New DatosActualizarTasa With {
                                                             .CodigoMoneda = tasa.CodigoMoneda,
                                                             .NuevoFactorCambio = tasa.NuevoFactorCambio,
                                                             .NuevaOperacionHaciaPrincipal = tasa.NuevaOperacionHaciaPrincipal,
                                                             .CodigoUsuario = usuario,
                                                             .Observacion = $"Recalculo por cambio de moneda principal a {nuevaPrincipal}"
                                                         },
                                                         Cts).ConfigureAwait(False)

                                                     If Not resTasa.Exitoso Then
                                                         Return resTasa
                                                     End If
                                                 Next
                                             End If

                                             Return ResultadoSql.Exito()
                                         End Function)
        End Function

    End Class

End Namespace