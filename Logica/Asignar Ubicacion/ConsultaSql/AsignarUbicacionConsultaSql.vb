Imports System.Threading
Imports Microsoft.Data.SqlClient
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.AsignarUbicacionModels
Imports Dapper
Imports System.Data
Public Class AsignarUbicacionConsultaSql
    Inherits ConsultaSqlBase
    Implements IAsignarUbicacionConsultaSql

    Public Function ConsultaBuscarDeposito(Conn As SqlConnection,
                                                 Transaccion As SqlTransaction,
                                                 Datos As DatosBuscarDeposito, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarDeposito)) Implements IAsignarUbicacionConsultaSql.ConsultaBuscarDeposito

        Return EjecutarConsultaAsync(Of ResultadoBuscarDeposito)(Async Function()
                                                                     Dim Consulta As String = "SELECT TOP 1
    RTRIM(D.c_descripcion) AS DescripcionDeposito,
    ISNULL(M.ID_INVENTARIO, 0) AS IdInventarioActivo
FROM dbo.MA_DEPOSITO AS D
LEFT JOIN [VENTAS].[dbo].[INVENTARIO_MAESTRO] AS M
    ON M.CODIGO_DEPOSITO COLLATE SQL_Latin1_General_CP1_CI_AS = D.c_coddeposito
    AND M.ESTADO COLLATE SQL_Latin1_General_CP1_CI_AS = 'ABIERTO'
WHERE D.c_coddeposito = @CodigoDeposito and D.c_visible = 1;"
                                                                     Dim Comando = New CommandDefinition(Consulta, Datos,
Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)
                                                                     Dim Resultado = Await Conn.QueryFirstOrDefaultAsync(Of ResultadoBuscarDeposito)(Comando).ConfigureAwait(False)
                                                                     If Resultado Is Nothing Then
                                                                         Return ResultadoSql(Of ResultadoBuscarDeposito).Fallo("Depósito no encontrado")
                                                                     End If
                                                                     Return ResultadoSql(Of ResultadoBuscarDeposito).Exito(Resultado)

                                                                 End Function)

    End Function
    Public Function ConsultaBuscarCodigo(Conn As SqlConnection,
                                         Datos As DatosBuscarCodigo,
                                         Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo)) Implements IAsignarUbicacionConsultaSql.ConsultaBuscarCodigo

        Return EjecutarConsultaAsync(Of ResultadoBuscarCodigo)(Async Function()
                                                                   ' NOTA: Reemplaza Modern_Spanish_CI_AS por el resultado exacto de
                                                                   ' SELECT DATABASEPROPERTYEX('VENTAS', 'Collation')
                                                                   Dim Consulta As String = "
DECLARE @CodEntrada VARCHAR(50) = RTRIM(LTRIM(@CodigoProducto));
DECLARE @CodDep     VARCHAR(20) = RTRIM(LTRIM(@CodigoDeposito));
DECLARE @CodReal    VARCHAR(50);

SELECT TOP 1 @CodReal = RTRIM(c_codnasa)
FROM dbo.MA_CODIGOS WITH (NOLOCK)
WHERE c_codigo = @CodEntrada;

SET @CodReal = ISNULL(@CodReal, @CodEntrada);

DECLARE @CodRealN NVARCHAR(50) = @CodReal;
DECLARE @CodDepN  NVARCHAR(50) = @CodDep;


SELECT TOP 1
    RTRIM(P.c_Codigo)                                                              AS Codigo,
    RTRIM(P.c_Descri)                                                              AS Descripcion,
    RTRIM(ISNULL(P.c_Marca, ''))                                                   AS Marca,
    RTRIM(ISNULL(P.c_Modelo, ''))                                                  AS Modelo,
    RTRIM(ISNULL(U.UbicacionActual, ''))                                           AS UbicacionActual,
    CAST(ISNULL(D.n_cantidad, 0) - ISNULL(PV.PreVentaNeta, 0) AS DECIMAL(18, 2))   AS CantidadTeorica,
    CAST(ISNULL(IC.TotalYaContado, 0) AS DECIMAL(18, 2))                           AS CantidadContada
FROM dbo.MA_PRODUCTOS AS P WITH (NOLOCK)
LEFT JOIN dbo.MA_DEPOPROD AS D WITH (NOLOCK)
    ON D.c_codarticulo = @CodReal
    AND D.c_coddeposito = @CodDep
OUTER APPLY (
    SELECT TOP 1
        E.CU_MASCARA AS UbicacionActual
    FROM dbo.MA_UBICACIONxPRODUCTO AS E WITH (NOLOCK)
    WHERE E.CU_PRODUCTO = @CodReal   
      AND E.CU_DEPOSITO = @CodDep      
) AS U
OUTER APPLY (
    SELECT
        ISNULL(SUM(
            CASE
                WHEN V.MONEDA LIKE N'%DEVOLUCION%' THEN -ISNULL(V.CANTIDAD, 0)
                WHEN V.MONEDA NOT LIKE N'%DEVOLUCION%' THEN ISNULL(V.CANTIDAD, 0)
                ELSE 0
            END
        ), 0) AS PreVentaNeta
    FROM [VENTAS].[dbo].[PRE_REGISTROVENTAS] AS V WITH (NOLOCK)
    WHERE V.COD_LOCALIDAD = @CodDepN
      AND V.CODIGO = @CodRealN
) AS PV
OUTER APPLY (
    SELECT
        ISNULL(SUM(I.CANTIDAD_CONTADA), 0) AS TotalYaContado
    FROM [VENTAS].[dbo].[INVENTARIO_CONTEO] AS I WITH (NOLOCK)
    WHERE I.ID_INVENTARIO = @IdInventario
      AND I.CODIGO_PRODUCTO = @CodReal
      AND I.ESTADO = 'ACTIVO'
) AS IC
WHERE P.c_Codigo = @CodReal;"

                                                                   Dim Comando = New CommandDefinition(Consulta,
                                                                                                       Datos,
                                                                                                       transaction:=Nothing,
                                                                                                       commandType:=CommandType.Text,
                                                                                                       cancellationToken:=Cts)

                                                                   Dim resultado = Await Conn.QueryFirstOrDefaultAsync(Of ResultadoBuscarCodigo)(Comando).ConfigureAwait(False)
                                                                   If resultado Is Nothing Then
                                                                       Return ResultadoSql(Of ResultadoBuscarCodigo).Fallo("Código no encontrado en la base de datos.")
                                                                   End If

                                                                   Return ResultadoSql(Of ResultadoBuscarCodigo).Exito(resultado)
                                                               End Function)
    End Function

    Public Function ConsultaBuscarUbicacionCodigo(Conn As SqlConnection,
                                                  Transaccion As SqlTransaction,
                                                  Datos As DatosConsultarUbicacion,
                                                  Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoConsultarUbicacion)) Implements IAsignarUbicacionConsultaSql.ConsultaBuscarUbicacionCodigo

        Return EjecutarConsultaAsync(Of ResultadoConsultarUbicacion)(Async Function()
                                                                         Dim Consulta As String = "dbo.ConsultaUbicacionCodigo"
                                                                         Dim Comando = New CommandDefinition(Consulta, New With {Datos.CodigoDeposito,
                                                                                                             Datos.CodigoProducto},
Transaccion, commandType:=CommandType.StoredProcedure, cancellationToken:=Cts)
                                                                         Dim Resultado = Await Conn.QueryFirstOrDefaultAsync(Of ResultadoConsultarUbicacion)(Comando).ConfigureAwait(False)
                                                                         'Como es una consulta para verificar si existe o no, se retorna
                                                                         Return ResultadoSql(Of ResultadoConsultarUbicacion).Exito(Resultado)

                                                                     End Function)



    End Function

    Public Function ConsultaInsertarUbicacion(Conn As SqlConnection,
                                              Transaccion As SqlTransaction,
                                              Datos As IEnumerable(Of DatosInsertarUbicacionProducto),
                                              Cts As CancellationToken) As Task(Of ResultadoSql) Implements IAsignarUbicacionConsultaSql.ConsultaInsertarUbicacion

        Return EjecutarConsultaAsync(Async Function()
                                         Dim Consulta As String = "dbo.ConsultaInsertarActualizarUbicacion"
                                         Dim comando = New CommandDefinition(Consulta, Datos, Transaccion, commandType:=CommandType.StoredProcedure, cancellationToken:=Cts)
                                         Dim Resultado = Await Conn.ExecuteAsync(comando).ConfigureAwait(False)
                                         'verificamos que si afecto la consulta
                                         If Resultado > 0 Then
                                             Return ResultadoSql.Exito
                                         Else
                                             Return ResultadoSql.Fallo("Error al actualizar en la base de datos")
                                         End If

                                     End Function)




    End Function

    Public Function ConsultaInsertarConteoInventario(Conn As SqlConnection,
                                                     Transaccion As SqlTransaction,
                                                     Datos As IEnumerable(Of DatosInsertarConteoInventario),
                                                     Cts As CancellationToken) As Task(Of ResultadoSql) Implements IAsignarUbicacionConsultaSql.ConsultaInsertarConteoInventario

        Return EjecutarConsultaAsync(Async Function()
                                         Dim ListaDatos = Datos?.ToList()
                                         If ListaDatos Is Nothing OrElse ListaDatos.Count = 0 Then
                                             Return ResultadoSql.Fallo("No hay registros de conteo para guardar en el inventario.")
                                         End If

                                         ' 1. Si algún producto se contó en modo "Validar / Reemplazar",
                                         ' anulamos sus conteos previos activos en este IdInventario (sin hacer DELETE)
                                         Dim ItemsAReemplazar = ListaDatos.Where(Function(x) x.ReemplazarConteoAnterior).ToList()

                                         If ItemsAReemplazar.Count > 0 Then
                                             Dim ConsultaAnular As String = "UPDATE [VENTAS].[dbo].[INVENTARIO_CONTEO] " &
                                                                            "SET [ESTADO] = 'ANULADO' " &
                                                                            "WHERE [ID_INVENTARIO] = @IdInventario " &
                                                                            "  AND [CODIGO_PRODUCTO] COLLATE SQL_Latin1_General_CP1_CI_AS = @CodigoProducto " &
                                                                            "  AND [ESTADO] COLLATE SQL_Latin1_General_CP1_CI_AS = 'ACTIVO';"

                                             Dim ComandoAnular = New CommandDefinition(ConsultaAnular,
                                                                                       ItemsAReemplazar,
                                                                                       Transaccion,
                                                                                       commandType:=CommandType.Text,
                                                                                       cancellationToken:=Cts)

                                             Await Conn.ExecuteAsync(ComandoAnular).ConfigureAwait(False)
                                         End If

                                         ' 2. Insertamos todos los conteos nuevos de esta ubicación como registros ACTIVOS
                                         Dim ConsultaInsertar As String = "INSERT INTO [VENTAS].[dbo].[INVENTARIO_CONTEO] " &
                                                                          "( " &
                                                                          "    [ID_INVENTARIO], " &
                                                                          "    [CODIGO_PRODUCTO], " &
                                                                          "    [CODIGO_DEPOSITO], " &
                                                                          "    [UBICACION], " &
                                                                          "    [CANTIDAD_CONTADA], " &
                                                                          "    [CANTIDAD_TEORICA_MOMENTO] " &
                                                                          ") " &
                                                                          "VALUES " &
                                                                          "( " &
                                                                          "    @IdInventario, " &
                                                                          "    @CodigoProducto, " &
                                                                          "    @CodigoDeposito, " &
                                                                          "    @Ubicacion, " &
                                                                          "    @CantidadContada, " &
                                                                          "    @CantidadTeoricaMomento " &
                                                                          ");"

                                         Dim ComandoInsertar = New CommandDefinition(ConsultaInsertar,
                                                                                     ListaDatos,
                                                                                     Transaccion,
                                                                                     commandType:=CommandType.Text,
                                                                                     cancellationToken:=Cts)

                                         Dim FilasAfectadas As Integer = Await Conn.ExecuteAsync(ComandoInsertar).ConfigureAwait(False)

                                         If FilasAfectadas <> ListaDatos.Count Then
                                             Return ResultadoSql.Fallo($"Solo se registraron {FilasAfectadas} de {ListaDatos.Count} conteos. Se revertirán todos los cambios.")
                                         End If

                                         Return ResultadoSql.Exito()
                                     End Function)
    End Function
    Public Function ConsultaValidarInventarioAbierto(Conn As SqlConnection,
                                                     Transaccion As SqlTransaction,
                                                     IdInventario As Integer,
                                                     CodigoDeposito As String,
                                                     Cts As CancellationToken) As Task(Of ResultadoSql) Implements IAsignarUbicacionConsultaSql.ConsultaValidarInventarioAbierto

        Return EjecutarConsultaAsync(Async Function()
                                         Dim Consulta As String = "SELECT COUNT(1) " &
                                                                  "FROM [VENTAS].[dbo].[INVENTARIO_MAESTRO] " &
                                                                  "WHERE [ID_INVENTARIO] = @IdInventario " &
                                                                  "  AND [CODIGO_DEPOSITO] COLLATE SQL_Latin1_General_CP1_CI_AS = @CodigoDeposito " &
                                                                  "  AND [ESTADO] COLLATE SQL_Latin1_General_CP1_CI_AS = 'ABIERTO';"

                                         Dim Parametros = New With {
                                             .IdInventario = IdInventario,
                                             .CodigoDeposito = CodigoDeposito
                                         }

                                         Dim Comando = New CommandDefinition(Consulta,
                                                                             Parametros,
                                                                             Transaccion,
                                                                             commandType:=CommandType.Text,
                                                                             cancellationToken:=Cts)

                                         Dim Abierto As Integer = Await Conn.ExecuteScalarAsync(Of Integer)(Comando).ConfigureAwait(False)

                                         If Abierto <= 0 Then
                                             Return ResultadoSql.Fallo($"El inventario #{IdInventario} ya fue cerrado o no corresponde al depósito {CodigoDeposito}. No se guardaron cambios.")
                                         End If

                                         Return ResultadoSql.Exito()
                                     End Function)
    End Function

End Class
