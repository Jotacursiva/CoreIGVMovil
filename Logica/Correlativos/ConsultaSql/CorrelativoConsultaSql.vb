Imports System.Data
Imports System.Linq
Imports System.Threading
Imports CoreIGVMovil.CorrelativoModels
Imports Dapper
Imports Microsoft.Data.SqlClient

Namespace Core

    Public Class CorrelativoConsultaSql
        Inherits ConsultaSqlBase
        Implements ICorrelativoConsultaSql

        Public Function ConsultaObtenerSiguienteCorrelativoAsync(Conn As SqlConnection,
                                                                 Transaccion As SqlTransaction,
                                                                 Solicitud As SolicitudCorrelativo,
                                                                 Cts As CancellationToken) As Task(Of ResultadoSql(Of CorrelativoGenerado)) Implements ICorrelativoConsultaSql.ConsultaObtenerSiguienteCorrelativoAsync
            Return EjecutarConsultaAsync(Of CorrelativoGenerado)(Async Function()
                                                                     If Transaccion Is Nothing Then
                                                                         Return ResultadoSql(Of CorrelativoGenerado).Fallo("La generación de correlativos requiere una transacción SQL activa.")
                                                                     End If

                                                                     If Solicitud Is Nothing OrElse String.IsNullOrWhiteSpace(Solicitud.ClaveTipo) Then
                                                                         Return ResultadoSql(Of CorrelativoGenerado).Fallo("El tipo de correlativo es obligatorio.")
                                                                     End If

                                                                     Dim consulta As String = "
                                                                         DECLARE @TipoNorm VARCHAR(40) = UPPER(LTRIM(RTRIM(@ClaveTipo)));
                                                                         DECLARE @Ambito VARCHAR(20) = NULL;
                                                                         DECLARE @PrefijoDef VARCHAR(20) = '';
                                                                         DECLARE @SeparadorDef VARCHAR(5) = '-';
                                                                         DECLARE @IncluirAmbitoDef BIT = 0;
                                                                         DECLARE @LongitudDef INT = 8;
                                                                         DECLARE @NumeroInicial BIGINT = 1;
                                                                         DECLARE @PermitirAutoCrear BIT = 1;
                                                                         DECLARE @TipoActivo BIT = 0;
                                                                         DECLARE @ClaveAmbito VARCHAR(100) = '';

                                                                         SELECT
                                                                             @Ambito = Ambito,
                                                                             @PrefijoDef = RTRIM(PrefijoPorDefecto),
                                                                             @SeparadorDef = Separador,
                                                                             @IncluirAmbitoDef = IncluirClaveAmbitoEnFormato,
                                                                             @LongitudDef = LongitudNumero,
                                                                             @NumeroInicial = NumeroInicial,
                                                                             @PermitirAutoCrear = PermitirAutoCrear,
                                                                             @TipoActivo = IsActivo
                                                                         FROM [VENTAS].[dbo].[DOC_TIPO_CORRELATIVO] WITH (NOLOCK)
                                                                         WHERE ClaveTipo COLLATE DATABASE_DEFAULT = @TipoNorm COLLATE DATABASE_DEFAULT;

                                                                         IF @Ambito IS NULL OR @TipoActivo = 0
                                                                         BEGIN
                                                                             THROW 51001, 'El tipo de correlativo no existe o se encuentra inactivo.', 1;
                                                                         END;

                                                                         IF NULLIF(LTRIM(RTRIM(ISNULL(@ClaveAmbitoManual, ''))), '') IS NOT NULL
                                                                         BEGIN
                                                                             SET @ClaveAmbito = UPPER(LTRIM(RTRIM(@ClaveAmbitoManual)));
                                                                         END
                                                                         ELSE IF @Ambito = 'GLOBAL'
                                                                         BEGIN
                                                                             SET @ClaveAmbito = 'GLOBAL';
                                                                         END
                                                                         ELSE IF @Ambito = 'LOCALIDAD'
                                                                         BEGIN
                                                                             SET @ClaveAmbito = UPPER(LTRIM(RTRIM(ISNULL(@Localidad, ''))));
                                                                         END
                                                                         ELSE IF @Ambito = 'EQUIPO'
                                                                         BEGIN
                                                                             SET @ClaveAmbito = UPPER(LTRIM(RTRIM(ISNULL(@IdDispositivo, ''))));
                                                                         END
                                                                         ELSE IF @Ambito = 'USUARIO'
                                                                         BEGIN
                                                                             SET @ClaveAmbito = UPPER(LTRIM(RTRIM(ISNULL(@CodigoUsuario, ''))));
                                                                         END;

                                                                         IF @ClaveAmbito = ''
                                                                         BEGIN
                                                                             THROW 51002, 'No se proporciono la clave de ambito requerida para el correlativo.', 1;
                                                                         END;

                                                                         DECLARE @ContadorActivo BIT = NULL;

                                                                         SELECT @ContadorActivo = IsActivo
                                                                         FROM [VENTAS].[dbo].[DOC_CORRELATIVO_CONTADOR] WITH (UPDLOCK, HOLDLOCK)
                                                                         WHERE ClaveTipo COLLATE DATABASE_DEFAULT = @TipoNorm COLLATE DATABASE_DEFAULT
                                                                           AND ClaveAmbito COLLATE DATABASE_DEFAULT = @ClaveAmbito COLLATE DATABASE_DEFAULT;

                                                                         IF @ContadorActivo IS NULL
                                                                         BEGIN
                                                                             IF @PermitirAutoCrear = 0
                                                                             BEGIN
                                                                                 THROW 51003, 'No existe un contador configurado para este documento y ambito.', 1;
                                                                             END;

                                                                             INSERT INTO [VENTAS].[dbo].[DOC_CORRELATIVO_CONTADOR] (
                                                                                 ClaveTipo,
                                                                                 ClaveAmbito,
                                                                                 Prefijo,
                                                                                 Separador,
                                                                                 IncluirClaveAmbitoEnFormato,
                                                                                 LongitudNumero,
                                                                                 UltimoNumero,
                                                                                 IsActivo,
                                                                                 FechaActualizacion
                                                                             )
                                                                             VALUES (
                                                                                 @TipoNorm,
                                                                                 @ClaveAmbito,
                                                                                 @PrefijoDef,
                                                                                 @SeparadorDef,
                                                                                 @IncluirAmbitoDef,
                                                                                 @LongitudDef,
                                                                                 @NumeroInicial - 1,
                                                                                 1,
                                                                                 SYSDATETIME()
                                                                             );
                                                                         END
                                                                         ELSE IF @ContadorActivo = 0
                                                                         BEGIN
                                                                             THROW 51004, 'El contador de correlativos para este ambito se encuentra inactivo.', 1;
                                                                         END;

                                                                         DECLARE @Resultado TABLE (
                                                                             ClaveTipo VARCHAR(40),
                                                                             ClaveAmbito VARCHAR(100),
                                                                             Prefijo VARCHAR(20),
                                                                             Separador VARCHAR(5),
                                                                             IncluirClaveAmbitoEnFormato BIT,
                                                                             LongitudNumero INT,
                                                                             Numero BIGINT
                                                                         );

                                                                         UPDATE [VENTAS].[dbo].[DOC_CORRELATIVO_CONTADOR]
                                                                         SET UltimoNumero = UltimoNumero + 1,
                                                                             FechaActualizacion = SYSDATETIME()
                                                                         OUTPUT
                                                                             INSERTED.ClaveTipo,
                                                                             INSERTED.ClaveAmbito,
                                                                             INSERTED.Prefijo,
                                                                             INSERTED.Separador,
                                                                             INSERTED.IncluirClaveAmbitoEnFormato,
                                                                             INSERTED.LongitudNumero,
                                                                             INSERTED.UltimoNumero
                                                                         INTO @Resultado
                                                                         WHERE ClaveTipo COLLATE DATABASE_DEFAULT = @TipoNorm COLLATE DATABASE_DEFAULT
                                                                           AND ClaveAmbito COLLATE DATABASE_DEFAULT = @ClaveAmbito COLLATE DATABASE_DEFAULT
                                                                           AND IsActivo = 1;

                                                                         SELECT TOP 1
                                                                             R.ClaveTipo,
                                                                             @Ambito AS Ambito,
                                                                             R.ClaveAmbito,
                                                                             RTRIM(R.Prefijo) AS Prefijo,
                                                                             R.Numero,
                                                                             CONCAT(
                                                                                 CASE WHEN LTRIM(RTRIM(R.Prefijo)) <> '' THEN RTRIM(R.Prefijo) + R.Separador ELSE '' END,
                                                                                 CASE WHEN R.IncluirClaveAmbitoEnFormato = 1 AND R.ClaveAmbito <> 'GLOBAL' THEN RTRIM(R.ClaveAmbito) + R.Separador ELSE '' END,
                                                                                 CASE
                                                                                     WHEN LEN(CAST(R.Numero AS VARCHAR(30))) >= R.LongitudNumero THEN CAST(R.Numero AS VARCHAR(30))
                                                                                     ELSE RIGHT(REPLICATE('0', R.LongitudNumero) + CAST(R.Numero AS VARCHAR(30)), R.LongitudNumero)
                                                                                 END
                                                                             ) AS NumeroFormateado
                                                                         FROM @Resultado AS R;"

                                                                     Dim parametros As New DynamicParameters()
                                                                     parametros.Add("@ClaveTipo", Solicitud.ClaveTipo.Trim(), DbType.AnsiString, size:=40)
                                                                     parametros.Add("@CodigoUsuario", If(Solicitud.CodigoUsuario, String.Empty).Trim(), DbType.AnsiString, size:=30)
                                                                     parametros.Add("@Localidad", If(Solicitud.Localidad, String.Empty).Trim(), DbType.AnsiString, size:=50)
                                                                     parametros.Add("@IdDispositivo", If(Solicitud.IdDispositivo, String.Empty).Trim(), DbType.AnsiString, size:=100)
                                                                     parametros.Add("@ClaveAmbitoManual", If(Solicitud.ClaveAmbitoManual, String.Empty).Trim(), DbType.AnsiString, size:=100)

                                                                     Dim comando As New CommandDefinition(
                                                                         consulta,
                                                                         parametros,
                                                                         Transaccion,
                                                                         commandType:=CommandType.Text,
                                                                         cancellationToken:=Cts)

                                                                     Dim generado = Await Conn.QueryFirstOrDefaultAsync(Of CorrelativoGenerado)(comando).ConfigureAwait(False)
                                                                     If generado Is Nothing OrElse generado.Numero <= 0 Then
                                                                         Return ResultadoSql(Of CorrelativoGenerado).Fallo($"No se pudo generar el correlativo para '{Solicitud.ClaveTipo}'.")
                                                                     End If

                                                                     Return ResultadoSql(Of CorrelativoGenerado).Exito(generado)
                                                                 End Function)
        End Function

        Public Function ConsultaPrevisualizarSiguienteAsync(Conn As SqlConnection,
                                                            Transaccion As SqlTransaction,
                                                            Solicitud As SolicitudCorrelativo,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of CorrelativoGenerado)) Implements ICorrelativoConsultaSql.ConsultaPrevisualizarSiguienteAsync
            Return EjecutarConsultaAsync(Of CorrelativoGenerado)(Async Function()
                                                                     If Solicitud Is Nothing OrElse String.IsNullOrWhiteSpace(Solicitud.ClaveTipo) Then
                                                                         Return ResultadoSql(Of CorrelativoGenerado).Fallo("El tipo de correlativo es obligatorio.")
                                                                     End If

                                                                     Dim consulta As String = "
                                                                         DECLARE @TipoNorm VARCHAR(40) = UPPER(LTRIM(RTRIM(@ClaveTipo)));
                                                                         DECLARE @Ambito VARCHAR(20) = NULL;
                                                                         DECLARE @PrefijoDef VARCHAR(20) = '';
                                                                         DECLARE @SeparadorDef VARCHAR(5) = '-';
                                                                         DECLARE @IncluirAmbitoDef BIT = 0;
                                                                         DECLARE @LongitudDef INT = 8;
                                                                         DECLARE @NumeroInicial BIGINT = 1;
                                                                         DECLARE @ClaveAmbito VARCHAR(100) = '';

                                                                         SELECT
                                                                             @Ambito = Ambito,
                                                                             @PrefijoDef = RTRIM(PrefijoPorDefecto),
                                                                             @SeparadorDef = Separador,
                                                                             @IncluirAmbitoDef = IncluirClaveAmbitoEnFormato,
                                                                             @LongitudDef = LongitudNumero,
                                                                             @NumeroInicial = NumeroInicial
                                                                         FROM [VENTAS].[dbo].[DOC_TIPO_CORRELATIVO] WITH (NOLOCK)
                                                                         WHERE ClaveTipo COLLATE DATABASE_DEFAULT = @TipoNorm COLLATE DATABASE_DEFAULT
                                                                           AND IsActivo = 1;

                                                                         IF @Ambito IS NULL
                                                                         BEGIN
                                                                             SELECT TOP 0
                                                                                 CAST('' AS VARCHAR(40)) AS ClaveTipo,
                                                                                 CAST('' AS VARCHAR(20)) AS Ambito,
                                                                                 CAST('' AS VARCHAR(100)) AS ClaveAmbito,
                                                                                 CAST('' AS VARCHAR(20)) AS Prefijo,
                                                                                 CAST(0 AS BIGINT) AS Numero,
                                                                                 CAST('' AS VARCHAR(50)) AS NumeroFormateado;
                                                                             RETURN;
                                                                         END;

                                                                         IF NULLIF(LTRIM(RTRIM(ISNULL(@ClaveAmbitoManual, ''))), '') IS NOT NULL
                                                                             SET @ClaveAmbito = UPPER(LTRIM(RTRIM(@ClaveAmbitoManual)));
                                                                         ELSE IF @Ambito = 'GLOBAL'
                                                                             SET @ClaveAmbito = 'GLOBAL';
                                                                         ELSE IF @Ambito = 'LOCALIDAD'
                                                                             SET @ClaveAmbito = UPPER(LTRIM(RTRIM(ISNULL(@Localidad, ''))));
                                                                         ELSE IF @Ambito = 'EQUIPO'
                                                                             SET @ClaveAmbito = UPPER(LTRIM(RTRIM(ISNULL(@IdDispositivo, ''))));
                                                                         ELSE IF @Ambito = 'USUARIO'
                                                                             SET @ClaveAmbito = UPPER(LTRIM(RTRIM(ISNULL(@CodigoUsuario, ''))));

                                                                         DECLARE @Prefijo VARCHAR(20) = @PrefijoDef;
                                                                         DECLARE @Separador VARCHAR(5) = @SeparadorDef;
                                                                         DECLARE @IncluirAmbito BIT = @IncluirAmbitoDef;
                                                                         DECLARE @Longitud INT = @LongitudDef;
                                                                         DECLARE @Siguiente BIGINT = @NumeroInicial;

                                                                         SELECT
                                                                             @Prefijo = RTRIM(Prefijo),
                                                                             @Separador = Separador,
                                                                             @IncluirAmbito = IncluirClaveAmbitoEnFormato,
                                                                             @Longitud = LongitudNumero,
                                                                             @Siguiente = UltimoNumero + 1
                                                                         FROM [VENTAS].[dbo].[DOC_CORRELATIVO_CONTADOR] WITH (NOLOCK)
                                                                         WHERE ClaveTipo COLLATE DATABASE_DEFAULT = @TipoNorm COLLATE DATABASE_DEFAULT
                                                                           AND ClaveAmbito COLLATE DATABASE_DEFAULT = @ClaveAmbito COLLATE DATABASE_DEFAULT
                                                                           AND IsActivo = 1;

                                                                         SELECT
                                                                             @TipoNorm AS ClaveTipo,
                                                                             @Ambito AS Ambito,
                                                                             @ClaveAmbito AS ClaveAmbito,
                                                                             @Prefijo AS Prefijo,
                                                                             @Siguiente AS Numero,
                                                                             CONCAT(
                                                                                 CASE WHEN LTRIM(RTRIM(@Prefijo)) <> '' THEN RTRIM(@Prefijo) + @Separador ELSE '' END,
                                                                                 CASE WHEN @IncluirAmbito = 1 AND @ClaveAmbito <> 'GLOBAL' THEN RTRIM(@ClaveAmbito) + @Separador ELSE '' END,
                                                                                 CASE
                                                                                     WHEN LEN(CAST(@Siguiente AS VARCHAR(30))) >= @Longitud THEN CAST(@Siguiente AS VARCHAR(30))
                                                                                     ELSE RIGHT(REPLICATE('0', @Longitud) + CAST(@Siguiente AS VARCHAR(30)), @Longitud)
                                                                                 END
                                                                             ) AS NumeroFormateado;"

                                                                     Dim parametros As New DynamicParameters()
                                                                     parametros.Add("@ClaveTipo", Solicitud.ClaveTipo.Trim(), DbType.AnsiString, size:=40)
                                                                     parametros.Add("@CodigoUsuario", If(Solicitud.CodigoUsuario, String.Empty).Trim(), DbType.AnsiString, size:=30)
                                                                     parametros.Add("@Localidad", If(Solicitud.Localidad, String.Empty).Trim(), DbType.AnsiString, size:=50)
                                                                     parametros.Add("@IdDispositivo", If(Solicitud.IdDispositivo, String.Empty).Trim(), DbType.AnsiString, size:=100)
                                                                     parametros.Add("@ClaveAmbitoManual", If(Solicitud.ClaveAmbitoManual, String.Empty).Trim(), DbType.AnsiString, size:=100)

                                                                     Dim comando As New CommandDefinition(
                                                                         consulta,
                                                                         parametros,
                                                                         Transaccion,
                                                                         commandType:=CommandType.Text,
                                                                         cancellationToken:=Cts)

                                                                     Dim estimado = Await Conn.QueryFirstOrDefaultAsync(Of CorrelativoGenerado)(comando).ConfigureAwait(False)
                                                                     If estimado Is Nothing OrElse estimado.Numero <= 0 Then
                                                                         Return ResultadoSql(Of CorrelativoGenerado).Fallo($"No se encontró configuración activa para '{Solicitud.ClaveTipo}'.")
                                                                     End If

                                                                     Return ResultadoSql(Of CorrelativoGenerado).Exito(estimado)
                                                                 End Function)
        End Function

        Public Function ConsultaListarContadoresAsync(Conn As SqlConnection,
                                                      Transaccion As SqlTransaction,
                                                      ClaveTipoFiltro As String,
                                                      Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of ContadorCorrelativoDb))) Implements ICorrelativoConsultaSql.ConsultaListarContadoresAsync
            Return EjecutarConsultaAsync(Of List(Of ContadorCorrelativoDb))(Async Function()
                                                                                Dim consulta As String = "SELECT
                                                                                    C.ClaveTipo,
                                                                                    T.Nombre AS NombreTipo,
                                                                                    T.Ambito,
                                                                                    C.ClaveAmbito,
                                                                                    RTRIM(C.Prefijo) AS Prefijo,
                                                                                    C.Separador,
                                                                                    C.IncluirClaveAmbitoEnFormato,
                                                                                    C.LongitudNumero,
                                                                                    C.UltimoNumero,
                                                                                    CONCAT(
                                                                                        CASE WHEN LTRIM(RTRIM(C.Prefijo)) <> '' THEN RTRIM(C.Prefijo) + C.Separador ELSE '' END,
                                                                                        CASE WHEN C.IncluirClaveAmbitoEnFormato = 1 AND C.ClaveAmbito <> 'GLOBAL' THEN RTRIM(C.ClaveAmbito) + C.Separador ELSE '' END,
                                                                                        CASE
                                                                                            WHEN LEN(CAST(C.UltimoNumero + 1 AS VARCHAR(30))) >= C.LongitudNumero THEN CAST(C.UltimoNumero + 1 AS VARCHAR(30))
                                                                                            ELSE RIGHT(REPLICATE('0', C.LongitudNumero) + CAST(C.UltimoNumero + 1 AS VARCHAR(30)), C.LongitudNumero)
                                                                                        END
                                                                                    ) AS SiguienteFormateado,
                                                                                    C.IsActivo,
                                                                                    C.FechaActualizacion
                                                                                FROM [VENTAS].[dbo].[DOC_CORRELATIVO_CONTADOR] AS C WITH (NOLOCK)
                                                                                INNER JOIN [VENTAS].[dbo].[DOC_TIPO_CORRELATIVO] AS T WITH (NOLOCK)
                                                                                    ON T.ClaveTipo = C.ClaveTipo
                                                                                WHERE (@ClaveTipoFiltro = '' OR C.ClaveTipo COLLATE DATABASE_DEFAULT = @ClaveTipoFiltro COLLATE DATABASE_DEFAULT)
                                                                                ORDER BY C.ClaveTipo ASC, C.ClaveAmbito ASC;"

                                                                                Dim parametros As New DynamicParameters()
                                                                                parametros.Add("@ClaveTipoFiltro", If(ClaveTipoFiltro, String.Empty).Trim().ToUpperInvariant(), DbType.AnsiString, size:=40)

                                                                                Dim comando As New CommandDefinition(
                                                                                    consulta,
                                                                                    parametros,
                                                                                    Transaccion,
                                                                                    commandType:=CommandType.Text,
                                                                                    cancellationToken:=Cts)

                                                                                Dim lista = (Await Conn.QueryAsync(Of ContadorCorrelativoDb)(comando).ConfigureAwait(False)).ToList()
                                                                                Return ResultadoSql(Of List(Of ContadorCorrelativoDb)).Exito(lista)
                                                                            End Function)
        End Function

        Public Function ConsultaAjustarContadorAsync(Conn As SqlConnection,
                                                     Transaccion As SqlTransaction,
                                                     Datos As DatosAjusteCorrelativo,
                                                     Cts As CancellationToken) As Task(Of ResultadoSql) Implements ICorrelativoConsultaSql.ConsultaAjustarContadorAsync
            Return EjecutarConsultaAsync(Async Function()
                                             If Datos Is Nothing OrElse String.IsNullOrWhiteSpace(Datos.ClaveTipo) OrElse String.IsNullOrWhiteSpace(Datos.ClaveAmbito) Then
                                                 Return ResultadoSql.Fallo("El tipo de documento y la clave de ámbito son obligatorios.")
                                             End If

                                             If Datos.NuevoUltimoNumero < 0 OrElse Datos.LongitudNumero < 1 OrElse Datos.LongitudNumero > 18 Then
                                                 Return ResultadoSql.Fallo("El número o la longitud especificada no son válidos.")
                                             End If

                                             Dim consulta As String = "MERGE [VENTAS].[dbo].[DOC_CORRELATIVO_CONTADOR] AS destino
                                                 USING (SELECT @ClaveTipo AS ClaveTipo, @ClaveAmbito AS ClaveAmbito) AS origen
                                                     ON destino.ClaveTipo COLLATE DATABASE_DEFAULT = origen.ClaveTipo COLLATE DATABASE_DEFAULT
                                                    AND destino.ClaveAmbito COLLATE DATABASE_DEFAULT = origen.ClaveAmbito COLLATE DATABASE_DEFAULT
                                                 WHEN MATCHED THEN
                                                     UPDATE SET
                                                         Prefijo = @Prefijo,
                                                         Separador = @Separador,
                                                         IncluirClaveAmbitoEnFormato = @IncluirClaveAmbitoEnFormato,
                                                         LongitudNumero = @LongitudNumero,
                                                         UltimoNumero = @NuevoUltimoNumero,
                                                         IsActivo = @IsActivo,
                                                         FechaActualizacion = SYSDATETIME()
                                                 WHEN NOT MATCHED THEN
                                                     INSERT (
                                                         ClaveTipo,
                                                         ClaveAmbito,
                                                         Prefijo,
                                                         Separador,
                                                         IncluirClaveAmbitoEnFormato,
                                                         LongitudNumero,
                                                         UltimoNumero,
                                                         IsActivo,
                                                         FechaActualizacion
                                                     )
                                                     VALUES (
                                                         @ClaveTipo,
                                                         @ClaveAmbito,
                                                         @Prefijo,
                                                         @Separador,
                                                         @IncluirClaveAmbitoEnFormato,
                                                         @LongitudNumero,
                                                         @NuevoUltimoNumero,
                                                         @IsActivo,
                                                         SYSDATETIME()
                                                     );"

                                             Dim parametros As New DynamicParameters()
                                             parametros.Add("@ClaveTipo", Datos.ClaveTipo.Trim().ToUpperInvariant(), DbType.AnsiString, size:=40)
                                             parametros.Add("@ClaveAmbito", Datos.ClaveAmbito.Trim().ToUpperInvariant(), DbType.AnsiString, size:=100)
                                             parametros.Add("@Prefijo", If(Datos.Prefijo, String.Empty).Trim(), DbType.AnsiString, size:=20)
                                             parametros.Add("@Separador", If(Datos.Separador, String.Empty), DbType.AnsiString, size:=5)
                                             parametros.Add("@IncluirClaveAmbitoEnFormato", Datos.IncluirClaveAmbitoEnFormato, DbType.Boolean)
                                             parametros.Add("@LongitudNumero", Datos.LongitudNumero, DbType.Int32)
                                             parametros.Add("@NuevoUltimoNumero", Datos.NuevoUltimoNumero, DbType.Int64)
                                             parametros.Add("@IsActivo", Datos.IsActivo, DbType.Boolean)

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

    End Class

End Namespace