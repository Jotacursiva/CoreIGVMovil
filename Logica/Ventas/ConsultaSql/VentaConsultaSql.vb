Imports System.Data
Imports System.Linq
Imports System.Threading
Imports CoreIGVMovil.VentaModels
Imports Dapper
Imports Microsoft.Data.SqlClient

Namespace Core

    Public Class VentaConsultaSql
        Inherits ConsultaSqlBase
        Implements IVentaConsultaSql

        Public Function ConsultaBuscarProductosLocalAsync(ConnLocal As SqlConnection,
                                                          Filtro As String,
                                                          Limite As Integer,
                                                          Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of ProductoBusquedaLocal))) Implements IVentaConsultaSql.ConsultaBuscarProductosLocalAsync
            Return EjecutarConsultaAsync(Of List(Of ProductoBusquedaLocal))(Async Function()
                                                                                Dim textoLimpio As String = If(Filtro, String.Empty).Trim()
                                                                                If String.IsNullOrWhiteSpace(textoLimpio) Then
                                                                                    Return ResultadoSql(Of List(Of ProductoBusquedaLocal)).Exito(New List(Of ProductoBusquedaLocal)())
                                                                                End If

                                                                                Dim consulta As String = ";WITH AlternosCoincidentes AS (
                                                                                    SELECT
                                                                                        C.c_codnasa,
                                                                                        RTRIM(C.c_codigo) AS CodigoAlterno,
                                                                                        CASE
                                                                                            WHEN C.c_codigo = @Exacto THEN 1
                                                                                            WHEN C.c_codigo LIKE @Prefijo THEN 4
                                                                                            ELSE 6
                                                                                        END AS PrioridadAlterno,
                                                                                        ROW_NUMBER() OVER (
                                                                                            PARTITION BY C.c_codnasa
                                                                                            ORDER BY
                                                                                                CASE
                                                                                                    WHEN C.c_codigo = @Exacto THEN 0
                                                                                                    WHEN C.c_codigo LIKE @Prefijo THEN 1
                                                                                                    ELSE 2
                                                                                                END,
                                                                                                C.c_codigo ASC
                                                                                        ) AS Rn
                                                                                    FROM [dbo].[MA_CODIGOS] AS C WITH (NOLOCK)
                                                                                    WHERE C.c_codigo = @Exacto
                                                                                       OR C.c_codigo LIKE @Prefijo
                                                                                       OR C.c_codigo LIKE @Contiene
                                                                                ),
                                                                                TopCandidatos AS (
                                                                                    SELECT TOP (@Limite)
                                                                                        P.c_Codigo,
                                                                                        ISNULL(A.CodigoAlterno, '') AS CodigoAlterno,
                                                                                        CASE
                                                                                            WHEN P.c_Codigo = @Exacto THEN 0
                                                                                            WHEN A.PrioridadAlterno = 1 THEN 1
                                                                                            WHEN P.c_CodFabricante = @Exacto THEN 2
                                                                                            WHEN P.c_Codigo LIKE @Prefijo THEN 3
                                                                                            WHEN A.PrioridadAlterno = 4 THEN 4
                                                                                            WHEN P.c_CodFabricante LIKE @Prefijo THEN 5
                                                                                            WHEN A.PrioridadAlterno = 6 THEN 6
                                                                                            ELSE 7
                                                                                        END AS Prioridad
                                                                                    FROM [dbo].[MA_PRODUCTOS] AS P WITH (NOLOCK)
                                                                                    LEFT JOIN AlternosCoincidentes AS A
                                                                                        ON A.c_codnasa = P.c_Codigo
                                                                                       AND A.Rn = 1
                                                                                    WHERE ISNULL(P.n_Activo, 1) = 1
                                                                                      AND (
                                                                                            P.c_Codigo = @Exacto
                                                                                            OR P.c_CodFabricante = @Exacto
                                                                                            OR A.c_codnasa IS NOT NULL
                                                                                            OR P.c_Codigo LIKE @Prefijo
                                                                                            OR P.c_CodFabricante LIKE @Prefijo
                                                                                            OR P.c_Descri LIKE @Contiene
                                                                                            OR P.c_Marca LIKE @Contiene
                                                                                          )
                                                                                    ORDER BY Prioridad ASC, P.c_Descri ASC
                                                                                )
                                                                                SELECT
                                                                                    RTRIM(P.c_Codigo) AS Codigo,
                                                                                    RTRIM(ISNULL(P.c_CodFabricante, '')) AS CodigoFabricante,
                                                                                    TC.CodigoAlterno,
                                                                                    RTRIM(ISNULL(P.c_Departamento, '')) AS CodigoDepartamento,
                                                                                    RTRIM(P.c_Descri) AS Descripcion,
                                                                                    RTRIM(ISNULL(P.c_Marca, '')) AS Marca,
                                                                                    RTRIM(ISNULL(P.c_Presenta, '')) AS Presentacion,
                                                                                    CAST(ISNULL(P.n_Precio1, 0) AS DECIMAL(18, 4)) AS PrecioUnitarioOrigen,
                                                                                    CAST(ISNULL(P.n_CostoRep, 0) AS DECIMAL(18, 4)) AS CostoRepOrigen,
                                                                                    CAST(ISNULL(P.n_CostoAct, 0) AS DECIMAL(18, 4)) AS CostoActOrigen,
                                                                                    CAST(ISNULL(P.n_CostoPro, 0) AS DECIMAL(18, 4)) AS CostoProOrigen,
                                                                                    CAST(ISNULL(P.n_CostoAnt, 0) AS DECIMAL(18, 4)) AS CostoAntOrigen,
                                                                                    RTRIM(ISNULL(P.c_CodMoneda, '')) AS CodigoMonedaProducto,
                                                                                    CAST(ISNULL(P.n_Impuesto1, 0) AS DECIMAL(9, 4)) AS PorcentajeImpuesto,
                                                                                    CAST(ISNULL(EX.Disponible, 0) AS DECIMAL(18, 4)) AS ExistenciaDisponible
                                                                                FROM TopCandidatos AS TC
                                                                                INNER JOIN [dbo].[MA_PRODUCTOS] AS P WITH (NOLOCK)
                                                                                    ON P.c_Codigo = TC.c_Codigo
                                                                                OUTER APPLY (
                                                                                    SELECT SUM(ISNULL(D.n_cantidad, 0) - ISNULL(D.n_cant_comprometida, 0)) AS Disponible
                                                                                    FROM [dbo].[MA_DEPOPROD] AS D WITH (NOLOCK)
                                                                                    WHERE D.c_codarticulo = P.c_Codigo
                                                                                ) AS EX
                                                                                ORDER BY TC.Prioridad ASC, P.c_Descri ASC;"

                                                                                Dim parametros As New DynamicParameters()
                                                                                parametros.Add("@Limite", Math.Max(1, Math.Min(50, Limite)), DbType.Int32)
                                                                                parametros.Add("@Exacto", textoLimpio, DbType.String, size:=100)
                                                                                parametros.Add("@Prefijo", $"{textoLimpio}%", DbType.String, size:=102)
                                                                                parametros.Add("@Contiene", $"%{textoLimpio}%", DbType.String, size:=104)

                                                                                Dim comando As New CommandDefinition(
                                                                                    consulta,
                                                                                    parametros,
                                                                                    commandType:=CommandType.Text,
                                                                                    cancellationToken:=Cts)

                                                                                Dim lista = (Await ConnLocal.QueryAsync(Of ProductoBusquedaLocal)(comando).ConfigureAwait(False)).ToList()
                                                                                Return ResultadoSql(Of List(Of ProductoBusquedaLocal)).Exito(lista)
                                                                            End Function)
        End Function
        Public Function ConsultaBuscarProductoExactoLocalAsync(ConnLocal As SqlConnection,
                                                               Codigo As String,
                                                               Cts As CancellationToken) As Task(Of ResultadoSql(Of ProductoBusquedaLocal)) Implements IVentaConsultaSql.ConsultaBuscarProductoExactoLocalAsync
            Return EjecutarConsultaAsync(Of ProductoBusquedaLocal)(Async Function()
                                                                       Dim codigoLimpio As String = If(Codigo, String.Empty).Trim()
                                                                       If String.IsNullOrWhiteSpace(codigoLimpio) Then
                                                                           Return ResultadoSql(Of ProductoBusquedaLocal).Exito(Nothing)
                                                                       End If

                                                                       Dim consulta As String = "DECLARE @CodigoPrincipal NVARCHAR(30) = NULL;

                                                                       SELECT TOP 1 @CodigoPrincipal = P.c_Codigo
                                                                       FROM [dbo].[MA_PRODUCTOS] AS P WITH (NOLOCK)
                                                                       WHERE ISNULL(P.n_Activo, 1) = 1
                                                                         AND P.c_Codigo = @Codigo;

                                                                       IF @CodigoPrincipal IS NOT NULL
                                                                       BEGIN
                                                                           SELECT TOP 1
                                                                               RTRIM(P.c_Codigo) AS Codigo,
                                                                               RTRIM(ISNULL(P.c_CodFabricante, '')) AS CodigoFabricante,
                                                                               CAST('' AS NVARCHAR(50)) AS CodigoAlterno,
                                                                               RTRIM(P.c_Descri) AS Descripcion,
                                                                               RTRIM(ISNULL(P.c_Marca, '')) AS Marca,
                                                                               RTRIM(ISNULL(P.c_Presenta, '')) AS Presentacion,
                                                                               CAST(ISNULL(P.n_Precio1, 0) AS DECIMAL(18, 4)) AS PrecioUnitarioOrigen,
                                                                               RTRIM(ISNULL(P.c_CodMoneda, '')) AS CodigoMonedaProducto,
                                                                               CAST(ISNULL(P.n_Impuesto1, 0) AS DECIMAL(9, 4)) AS PorcentajeImpuesto,
                                                                               CAST(ISNULL(EX.Disponible, 0) AS DECIMAL(18, 4)) AS ExistenciaDisponible,
RTRIM(ISNULL(P.c_Departamento, '')) AS CodigoDepartamento,
CAST(ISNULL(P.n_CostoRep, 0) AS DECIMAL(18, 4)) AS CostoRepOrigen,
CAST(ISNULL(P.n_CostoAct, 0) AS DECIMAL(18, 4)) AS CostoActOrigen,
CAST(ISNULL(P.n_CostoPro, 0) AS DECIMAL(18, 4)) AS CostoProOrigen,
CAST(ISNULL(P.n_CostoAnt, 0) AS DECIMAL(18, 4)) AS CostoAntOrigen
                                                                           FROM [dbo].[MA_PRODUCTOS] AS P WITH (NOLOCK)
                                                                           OUTER APPLY (
                                                                               SELECT SUM(ISNULL(D.n_cantidad, 0) - ISNULL(D.n_cant_comprometida, 0)) AS Disponible
                                                                               FROM [dbo].[MA_DEPOPROD] AS D WITH (NOLOCK)
                                                                               WHERE D.c_codarticulo = P.c_Codigo
                                                                           ) AS EX
                                                                           WHERE P.c_Codigo = @CodigoPrincipal;
                                                                           RETURN;
                                                                       END;

                                                                       DECLARE @Coincidencias TABLE (
                                                                           c_Codigo NVARCHAR(30) PRIMARY KEY,
                                                                           CodigoAlterno NVARCHAR(50) NOT NULL
                                                                       );

                                                                       INSERT INTO @Coincidencias (c_Codigo, CodigoAlterno)
                                                                       SELECT
                                                                           X.c_Codigo,
                                                                           MAX(X.CodigoAlterno) AS CodigoAlterno
                                                                       FROM (
                                                                           SELECT
                                                                               P.c_Codigo,
                                                                               RTRIM(C.c_codigo) AS CodigoAlterno
                                                                           FROM [dbo].[MA_CODIGOS] AS C WITH (NOLOCK)
                                                                           INNER JOIN [dbo].[MA_PRODUCTOS] AS P WITH (NOLOCK)
                                                                               ON P.c_Codigo = C.c_codnasa
                                                                           WHERE C.c_codigo = @Codigo
                                                                             AND ISNULL(P.n_Activo, 1) = 1

                                                                           UNION ALL

                                                                           SELECT
                                                                               P.c_Codigo,
                                                                               CAST('' AS NVARCHAR(50)) AS CodigoAlterno
                                                                           FROM [dbo].[MA_PRODUCTOS] AS P WITH (NOLOCK)
                                                                           WHERE P.c_CodFabricante = @Codigo
                                                                             AND ISNULL(P.n_Activo, 1) = 1
                                                                       ) AS X
                                                                       GROUP BY X.c_Codigo;

                                                                       SELECT TOP 1
                                                                           RTRIM(P.c_Codigo) AS Codigo,
                                                                           RTRIM(ISNULL(P.c_CodFabricante, '')) AS CodigoFabricante,
                                                                           M.CodigoAlterno,
                                                                           RTRIM(P.c_Descri) AS Descripcion,
                                                                           RTRIM(ISNULL(P.c_Marca, '')) AS Marca,
                                                                           RTRIM(ISNULL(P.c_Presenta, '')) AS Presentacion,
                                                                           CAST(ISNULL(P.n_Precio1, 0) AS DECIMAL(18, 4)) AS PrecioUnitarioOrigen,
                                                                           RTRIM(ISNULL(P.c_CodMoneda, '')) AS CodigoMonedaProducto,
                                                                           CAST(ISNULL(P.n_Impuesto1, 0) AS DECIMAL(9, 4)) AS PorcentajeImpuesto,
                                                                           CAST(ISNULL(EX.Disponible, 0) AS DECIMAL(18, 4)) AS ExistenciaDisponible,
RTRIM(ISNULL(P.c_Departamento, '')) AS CodigoDepartamento,
CAST(ISNULL(P.n_CostoRep, 0) AS DECIMAL(18, 4)) AS CostoRepOrigen,
CAST(ISNULL(P.n_CostoAct, 0) AS DECIMAL(18, 4)) AS CostoActOrigen,
CAST(ISNULL(P.n_CostoPro, 0) AS DECIMAL(18, 4)) AS CostoProOrigen,
CAST(ISNULL(P.n_CostoAnt, 0) AS DECIMAL(18, 4)) AS CostoAntOrigen
                                                                       FROM @Coincidencias AS M
                                                                       INNER JOIN [dbo].[MA_PRODUCTOS] AS P WITH (NOLOCK)
                                                                           ON P.c_Codigo = M.c_Codigo
                                                                       OUTER APPLY (
                                                                           SELECT SUM(ISNULL(D.n_cantidad, 0) - ISNULL(D.n_cant_comprometida, 0)) AS Disponible
                                                                           FROM [dbo].[MA_DEPOPROD] AS D WITH (NOLOCK)
                                                                           WHERE D.c_codarticulo = P.c_Codigo
                                                                       ) AS EX
                                                                       WHERE (SELECT COUNT(1) FROM @Coincidencias) = 1;"

                                                                       Dim parametros As New DynamicParameters()
                                                                       parametros.Add("@Codigo", codigoLimpio, DbType.String, size:=50)

                                                                       Dim comando As New CommandDefinition(
                                                                           consulta,
                                                                           parametros,
                                                                           commandType:=CommandType.Text,
                                                                           cancellationToken:=Cts)

                                                                       Dim producto = Await ConnLocal.QueryFirstOrDefaultAsync(Of ProductoBusquedaLocal)(comando).ConfigureAwait(False)
                                                                       Return ResultadoSql(Of ProductoBusquedaLocal).Exito(producto)
                                                                   End Function)
        End Function

        Public Function ConsultaBuscarClientePorCedulaAsync(ConnPrincipal As SqlConnection,
                                                            Cedula As String,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of ClienteVentaDb)) Implements IVentaConsultaSql.ConsultaBuscarClientePorCedulaAsync
            Return EjecutarConsultaAsync(Of ClienteVentaDb)(Async Function()
                                                                Dim cedulaLimpia As String = If(Cedula, String.Empty).Trim()
                                                                If String.IsNullOrWhiteSpace(cedulaLimpia) Then
                                                                    Return ResultadoSql(Of ClienteVentaDb).Exito(Nothing)
                                                                End If

                                                                Dim consulta As String = "SELECT TOP 1
                                                                    RTRIM(c_Codigo) AS Cedula,
                                                                    RTRIM(ISNULL(c_Descri, '')) AS Nombre,
                                                                    RTRIM(ISNULL(c_Telefono, '')) AS Telefono,
                                                                    RTRIM(ISNULL(c_Direccion, '')) AS Direccion,
                                                                    CAST(0 AS DECIMAL(18, 2)) AS SaldoCreditoPrincipal,
                                                                    CAST(NULL AS DATETIME) AS UltimoCredito
                                                                FROM [VENTAS].[dbo].[MA_CLIENTES] WITH (NOLOCK)
                                                                WHERE RTRIM(c_Codigo) COLLATE DATABASE_DEFAULT = @Cedula COLLATE DATABASE_DEFAULT;"

                                                                Dim parametros As New DynamicParameters()
                                                                parametros.Add("@Cedula", cedulaLimpia, DbType.String, size:=30)

                                                                Dim comando As New CommandDefinition(
                                                                    consulta,
                                                                    parametros,
                                                                    commandType:=CommandType.Text,
                                                                    cancellationToken:=Cts)

                                                                Dim cliente = Await ConnPrincipal.QueryFirstOrDefaultAsync(Of ClienteVentaDb)(comando).ConfigureAwait(False)
                                                                Return ResultadoSql(Of ClienteVentaDb).Exito(cliente)
                                                            End Function)
        End Function

        Public Function ConsultaInsertarVentaCompletaAsync(ConnPrincipal As SqlConnection,
                                                           Transaccion As SqlTransaction,
                                                           CorrelativoNumero As Long,
                                                           NumeroVenta As String,
                                                           Datos As DatosGuardarVenta,
                                                           Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoGuardarVenta)) Implements IVentaConsultaSql.ConsultaInsertarVentaCompletaAsync
            Return EjecutarConsultaAsync(Of ResultadoGuardarVenta)(Async Function()
                                                                       If Transaccion Is Nothing Then
                                                                           Return ResultadoSql(Of ResultadoGuardarVenta).Fallo("El guardado de venta requiere una transacción SQL activa.")
                                                                       End If

                                                                       Dim sqlEncabezado As String = "INSERT INTO [VENTAS].[dbo].[VEN_VENTAS] (
                                                                           CorrelativoNumero,
                                                                           NumeroVenta,
                                                                           IdAperturaCaja,
                                                                           CodigoVendedor,
                                                                           NombreVendedor,
                                                                           Localidad,
                                                                           CedulaCliente,
                                                                           NombreCliente,
                                                                           TelefonoCliente,
                                                                           TipoCondicion,
                                                                           CodigoMonedaPrincipal,
                                                                           SubtotalPrincipal,
                                                                           ImpuestoPrincipal,
                                                                           TotalPrincipal,
                                                                           Estado,
                                                                           Observacion,
                                                                           FechaRegistro
                                                                       )
                                                                       OUTPUT
                                                                           INSERTED.IdVenta,
                                                                           INSERTED.CorrelativoNumero,
                                                                           RTRIM(INSERTED.NumeroVenta) AS NumeroVenta,
                                                                           RTRIM(INSERTED.Estado) AS Estado,
                                                                           INSERTED.TotalPrincipal,
                                                                           RTRIM(INSERTED.CodigoMonedaPrincipal) AS CodigoMonedaPrincipal,
                                                                           INSERTED.FechaRegistro
                                                                       VALUES (
                                                                           @CorrelativoNumero,
                                                                           @NumeroVenta,
                                                                           @IdAperturaCaja,
                                                                           @CodigoVendedor,
                                                                           @NombreVendedor,
                                                                           @Localidad,
                                                                           @CedulaCliente,
                                                                           @NombreCliente,
                                                                           @TelefonoCliente,
                                                                           @TipoCondicion,
                                                                           @CodigoMonedaPrincipal,
                                                                           @SubtotalPrincipal,
                                                                           @ImpuestoPrincipal,
                                                                           @TotalPrincipal,
                                                                           'PENDIENTE_COBRO',
                                                                           @Observacion,
                                                                           SYSDATETIME()
                                                                       );"

                                                                       Dim localidadParam As Object = If(String.IsNullOrWhiteSpace(Datos.Localidad), CObj(DBNull.Value), CObj(Datos.Localidad.Trim()))
                                                                       Dim cedulaParam As Object = If(String.IsNullOrWhiteSpace(Datos.CedulaCliente), CObj(DBNull.Value), CObj(Datos.CedulaCliente.Trim()))
                                                                       Dim telefonoParam As Object = If(String.IsNullOrWhiteSpace(Datos.TelefonoCliente), CObj(DBNull.Value), CObj(Datos.TelefonoCliente.Trim()))
                                                                       Dim obsParam As Object = If(String.IsNullOrWhiteSpace(Datos.Observacion), CObj(DBNull.Value), CObj(Datos.Observacion.Trim()))

                                                                       Dim paramsCab As New DynamicParameters()
                                                                       paramsCab.Add("@CorrelativoNumero", CorrelativoNumero, DbType.Int64)
                                                                       paramsCab.Add("@NumeroVenta", NumeroVenta.Trim(), DbType.AnsiString, size:=50)
                                                                       paramsCab.Add("@IdAperturaCaja", Datos.IdAperturaCaja, DbType.Int64)
                                                                       paramsCab.Add("@CodigoVendedor", Datos.CodigoVendedor.Trim(), DbType.AnsiString, size:=30)
                                                                       paramsCab.Add("@NombreVendedor", Datos.NombreVendedor.Trim(), DbType.AnsiString, size:=150)
                                                                       paramsCab.Add("@Localidad", localidadParam, DbType.AnsiString, size:=50)
                                                                       paramsCab.Add("@CedulaCliente", cedulaParam, DbType.AnsiString, size:=30)
                                                                       paramsCab.Add("@NombreCliente", Datos.NombreCliente.Trim(), DbType.AnsiString, size:=150)
                                                                       paramsCab.Add("@TelefonoCliente", telefonoParam, DbType.AnsiString, size:=50)
                                                                       paramsCab.Add("@TipoCondicion", Datos.TipoCondicion.Trim().ToUpperInvariant(), DbType.AnsiString, size:=20)
                                                                       paramsCab.Add("@CodigoMonedaPrincipal", Datos.CodigoMonedaPrincipal.Trim(), DbType.AnsiString, size:=15)
                                                                       paramsCab.Add("@SubtotalPrincipal", Datos.SubtotalPrincipal, DbType.Decimal, precision:=18, scale:=2)
                                                                       paramsCab.Add("@ImpuestoPrincipal", Datos.ImpuestoPrincipal, DbType.Decimal, precision:=18, scale:=2)
                                                                       paramsCab.Add("@TotalPrincipal", Datos.TotalPrincipal, DbType.Decimal, precision:=18, scale:=2)
                                                                       paramsCab.Add("@Observacion", obsParam, DbType.AnsiString, size:=250)

                                                                       Dim guardada = Await ConnPrincipal.QueryFirstOrDefaultAsync(Of ResultadoGuardarVenta)(
                                                                           New CommandDefinition(sqlEncabezado, paramsCab, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)).ConfigureAwait(False)

                                                                       If guardada Is Nothing OrElse guardada.IdVenta <= 0 Then
                                                                           Return ResultadoSql(Of ResultadoGuardarVenta).Fallo("No se pudo registrar el encabezado de la venta.")
                                                                       End If

                                                                       Dim sqlDetalle As String = "INSERT INTO [VENTAS].[dbo].[VEN_VENTA_DETALLE] (
    IdVenta,
    NumeroLinea,
    CodigoProducto,
    CodigoDepartamento,
    DescripcionProducto,
    Marca,
    Presentacion,
    Cantidad,
    CostoUnitarioPrincipal,
    PrecioUnitarioPrincipal,
    PorcentajeGananciaAplicado,
    PorcentajeMinimoDepartamento,
    PrecioEditadoManualmente,
    FormulaPoliticaAplicada,
    PorcentajeImpuesto,
    SubtotalPrincipal,
    ImpuestoPrincipal,
    TotalLineaPrincipal
)
VALUES (
    @IdVenta,
    @NumeroLinea,
    @CodigoProducto,
    @CodigoDepartamento,
    @DescripcionProducto,
    @Marca,
    @Presentacion,
    @Cantidad,
    @CostoUnitarioPrincipal,
    @PrecioUnitarioPrincipal,
    @PorcentajeGananciaAplicado,
    @PorcentajeMinimoDepartamento,
    @PrecioEditadoManualmente,
    @FormulaPoliticaAplicada,
    @PorcentajeImpuesto,
    @SubtotalPrincipal,
    @ImpuestoPrincipal,
    @TotalLineaPrincipal
);"

                                                                       For Each item In Datos.Detalles
                                                                           Dim porcAplicadoParam As Object = If(item.PorcentajeGananciaAplicado.HasValue, CObj(item.PorcentajeGananciaAplicado.Value), CObj(DBNull.Value))
                                                                           Dim porcMinParam As Object = If(item.PorcentajeMinimoDepartamento.HasValue, CObj(item.PorcentajeMinimoDepartamento.Value), CObj(DBNull.Value))
                                                                           Dim formulaParam As Object = If(String.IsNullOrWhiteSpace(item.FormulaPoliticaAplicada), CObj(DBNull.Value), CObj(item.FormulaPoliticaAplicada.Trim()))

                                                                           Dim paramsDet As New DynamicParameters()
                                                                           paramsDet.Add("@IdVenta", guardada.IdVenta, DbType.Int64)
                                                                           paramsDet.Add("@NumeroLinea", item.NumeroLinea, DbType.Int32)
                                                                           paramsDet.Add("@CodigoProducto", item.CodigoProducto.Trim(), DbType.AnsiString, size:=15)
                                                                           paramsDet.Add("@CodigoDepartamento", If(item.CodigoDepartamento, String.Empty).Trim(), DbType.AnsiString, size:=10)
                                                                           paramsDet.Add("@DescripcionProducto", item.DescripcionProducto.Trim(), DbType.AnsiString, size:=255)
                                                                           paramsDet.Add("@Marca", If(item.Marca, String.Empty).Trim(), DbType.AnsiString, size:=50)
                                                                           paramsDet.Add("@Presentacion", If(item.Presentacion, String.Empty).Trim(), DbType.AnsiString, size:=20)
                                                                           paramsDet.Add("@Cantidad", item.Cantidad, DbType.Decimal, precision:=18, scale:=4)
                                                                           paramsDet.Add("@CostoUnitarioPrincipal", item.CostoUnitarioPrincipal, DbType.Decimal, precision:=18, scale:=4)
                                                                           paramsDet.Add("@PrecioUnitarioPrincipal", item.PrecioUnitarioPrincipal, DbType.Decimal, precision:=18, scale:=4)
                                                                           paramsDet.Add("@PorcentajeGananciaAplicado", porcAplicadoParam, DbType.Decimal, precision:=9, scale:=4)
                                                                           paramsDet.Add("@PorcentajeMinimoDepartamento", porcMinParam, DbType.Decimal, precision:=9, scale:=4)
                                                                           paramsDet.Add("@PrecioEditadoManualmente", item.PrecioEditadoManualmente, DbType.Boolean)
                                                                           paramsDet.Add("@FormulaPoliticaAplicada", formulaParam, DbType.AnsiString, size:=20)
                                                                           paramsDet.Add("@PorcentajeImpuesto", item.PorcentajeImpuesto, DbType.Decimal, precision:=9, scale:=4)
                                                                           paramsDet.Add("@SubtotalPrincipal", item.SubtotalPrincipal, DbType.Decimal, precision:=18, scale:=2)
                                                                           paramsDet.Add("@ImpuestoPrincipal", item.ImpuestoPrincipal, DbType.Decimal, precision:=18, scale:=2)
                                                                           paramsDet.Add("@TotalLineaPrincipal", item.TotalLineaPrincipal, DbType.Decimal, precision:=18, scale:=2)

                                                                           Await ConnPrincipal.ExecuteAsync(
        New CommandDefinition(sqlDetalle, paramsDet, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)).ConfigureAwait(False)
                                                                       Next
                                                                       If Datos.TasasSnapshot IsNot Nothing AndAlso Datos.TasasSnapshot.Count > 0 Then
                                                                           Dim sqlTasa As String = "INSERT INTO [VENTAS].[dbo].[VEN_VENTA_TASAS_SNAPSHOT] (
                                                                               IdVenta,
                                                                               CodigoMoneda,
                                                                               FactorCambio,
                                                                               OperacionHaciaPrincipal,
                                                                               TotalEquivalente
                                                                           )
                                                                           VALUES (
                                                                               @IdVenta,
                                                                               @CodigoMoneda,
                                                                               @FactorCambio,
                                                                               @OperacionHaciaPrincipal,
                                                                               @TotalEquivalente
                                                                           );"

                                                                           For Each tasa In Datos.TasasSnapshot
                                                                               Dim paramsTasa As New DynamicParameters()
                                                                               paramsTasa.Add("@IdVenta", guardada.IdVenta, DbType.Int64)
                                                                               paramsTasa.Add("@CodigoMoneda", tasa.CodigoMoneda.Trim(), DbType.AnsiString, size:=15)
                                                                               paramsTasa.Add("@FactorCambio", tasa.FactorCambio, DbType.Decimal, precision:=18, scale:=6)
                                                                               paramsTasa.Add("@OperacionHaciaPrincipal", tasa.OperacionHaciaPrincipal.Trim().ToUpperInvariant(), DbType.AnsiStringFixedLength, size:=1)
                                                                               paramsTasa.Add("@TotalEquivalente", tasa.TotalEquivalente, DbType.Decimal, precision:=18, scale:=4)

                                                                               Await ConnPrincipal.ExecuteAsync(
                                                                                   New CommandDefinition(sqlTasa, paramsTasa, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)).ConfigureAwait(False)
                                                                           Next
                                                                       End If

                                                                       Return ResultadoSql(Of ResultadoGuardarVenta).Exito(guardada)
                                                                   End Function)
        End Function
        Public Function ConsultaObtenerPoliticaPreciosAsync(ConnPrincipal As SqlConnection,
                                                            Transaccion As SqlTransaction,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of PaquetePoliticaPrecios)) Implements IVentaConsultaSql.ConsultaObtenerPoliticaPreciosAsync
            Return EjecutarConsultaAsync(Of PaquetePoliticaPrecios)(Async Function()
                                                                        Dim consulta As String = "SELECT TOP 1
                                                                            IdPolitica,
                                                                            RTRIM(ClavePolitica) AS ClavePolitica,
                                                                            RTRIM(Descripcion) AS Descripcion,
                                                                            RTRIM(FormulaCalculo) AS FormulaCalculo,
                                                                            RTRIM(CampoCosto) AS CampoCosto,
                                                                            PorcentajeMinimoPorDefecto,
                                                                            BloquearSiCostoCero,
                                                                            IsActivo
                                                                        FROM [VENTAS].[dbo].[VEN_POLITICA_PRECIO] WITH (NOLOCK)
                                                                        WHERE IsActivo = 1
                                                                        ORDER BY IdPolitica ASC;

                                                                        SELECT
                                                                            RTRIM(CodigoDepartamento) AS CodigoDepartamento,
                                                                            RTRIM(ISNULL(Descripcion, '')) AS Descripcion,
                                                                            PorcentajeMinimo,
                                                                            PorcentajeSugerido,
                                                                            IsActivo
                                                                        FROM [VENTAS].[dbo].[VEN_DEPARTAMENTO_PORCENTAJE] WITH (NOLOCK)
                                                                        WHERE IsActivo = 1
                                                                        ORDER BY CodigoDepartamento ASC;"

                                                                        Dim comando As New CommandDefinition(
                                                                            consulta,
                                                                            transaction:=Transaccion,
                                                                            commandType:=CommandType.Text,
                                                                            cancellationToken:=Cts)

                                                                        Using multi = Await ConnPrincipal.QueryMultipleAsync(comando).ConfigureAwait(False)
                                                                            Dim politica = Await multi.ReadFirstOrDefaultAsync(Of PoliticaPrecioDb)().ConfigureAwait(False)
                                                                            Dim departamentos = (Await multi.ReadAsync(Of DepartamentoPorcentajeDb)().ConfigureAwait(False)).ToList()

                                                                            If politica Is Nothing Then
                                                                                politica = New PoliticaPrecioDb()
                                                                            End If

                                                                            Return ResultadoSql(Of PaquetePoliticaPrecios).Exito(New PaquetePoliticaPrecios With {
                                                                                .PoliticaActiva = politica,
                                                                                .Departamentos = departamentos
                                                                            })
                                                                        End Using
                                                                    End Function)
        End Function


    End Class



End Namespace