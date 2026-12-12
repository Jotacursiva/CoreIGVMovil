Imports System.Data
Imports System.Threading
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.InicioSesionModels
Imports Dapper
Imports Microsoft.Data.SqlClient

Namespace Logica
    Public Class InicioSesionConsultaSql
        Inherits ConsultaSqlBase
        Implements IInicioSesionConsultaSql

        Private Const BloqueSqlCargaSesion As String = "
            DECLARE @IsSuper BIT = 0;
            DECLARE @IdRolUsuario INT = NULL;
            DECLARE @ClaveOpcionInicial VARCHAR(80) = '';
            DECLARE @RutaInicialApp VARCHAR(100) = '';
            DECLARE @PlataformaNorm VARCHAR(15) = UPPER(LTRIM(RTRIM(ISNULL(@Plataforma, 'TODAS'))));
            DECLARE @TieneOpcionesEnOtraPlataforma BIT = 0;
            DECLARE @RequiereBaseLocal BIT = 0;
            DECLARE @RequiereAperturaCaja BIT = 0;

            IF @PlataformaNorm = ''
            BEGIN
                SET @PlataformaNorm = 'TODAS';
            END;

            DECLARE @RolesEfectivos TABLE (
                IdRol INT PRIMARY KEY,
                Clave VARCHAR(30) NOT NULL,
                NombreRol VARCHAR(80) NOT NULL,
                NivelJerarquia INT NOT NULL,
                EsPrincipal BIT NOT NULL,
                RequiereBaseLocal BIT NOT NULL,
                RequiereAperturaCaja BIT NOT NULL
            );

            DECLARE @OpcionesFinales TABLE (
                IdOpcion INT NOT NULL,
                IdPadre INT NULL,
                Clave VARCHAR(80) NOT NULL,
                Tipo VARCHAR(15) NOT NULL,
                Nombre VARCHAR(100) NOT NULL,
                RutaApp VARCHAR(100) NULL,
                Icono VARCHAR(50) NULL,
                Orden INT NOT NULL,
                PlataformaPermitida VARCHAR(15) NOT NULL
            );

            SELECT
                @IsSuper = ISNULL(IsSuperUsuario, 0),
                @IdRolUsuario = IdRol
            FROM [VENTAS].[dbo].[SEG_USUARIO_APK] WITH (NOLOCK)
            WHERE CodigoUsuario COLLATE DATABASE_DEFAULT = @CodUsuario COLLATE DATABASE_DEFAULT;

            IF @IdRolUsuario IS NOT NULL
            BEGIN
                ;WITH JerarquiaRoles AS (
                    SELECT
                        R.IdRol,
                        R.Clave,
                        R.Nombre AS NombreRol,
                        R.NivelJerarquia,
                        CAST(1 AS BIT) AS EsPrincipal,
                        ISNULL(R.RequiereBaseLocal, 0) AS RequiereBaseLocal,
                        ISNULL(R.RequiereAperturaCaja, 0) AS RequiereAperturaCaja,
                        CAST(',' + CAST(R.IdRol AS VARCHAR(20)) + ',' AS VARCHAR(MAX)) AS RutaVisitada
                    FROM [VENTAS].[dbo].[SEG_ROLES_APK] AS R WITH (NOLOCK)
                    WHERE R.IdRol = @IdRolUsuario
                      AND R.IsActivo = 1

                    UNION ALL

                    SELECT
                        RH.IdRol,
                        RH.Clave,
                        RH.Nombre AS NombreRol,
                        RH.NivelJerarquia,
                        CAST(0 AS BIT) AS EsPrincipal,
                        ISNULL(RH.RequiereBaseLocal, 0) AS RequiereBaseLocal,
                        ISNULL(RH.RequiereAperturaCaja, 0) AS RequiereAperturaCaja,
                        JR.RutaVisitada + CAST(RH.IdRol AS VARCHAR(20)) + ','
                    FROM JerarquiaRoles AS JR
                    INNER JOIN [VENTAS].[dbo].[SEG_ROL_COMPOSICION_APK] AS RC WITH (NOLOCK)
                        ON RC.IdRolPadre = JR.IdRol
                    INNER JOIN [VENTAS].[dbo].[SEG_ROLES_APK] AS RH WITH (NOLOCK)
                        ON RH.IdRol = RC.IdRolIncluido
                    WHERE RH.IsActivo = 1
                      AND CHARINDEX(',' + CAST(RH.IdRol AS VARCHAR(20)) + ',', JR.RutaVisitada) = 0
                )
                INSERT INTO @RolesEfectivos (IdRol, Clave, NombreRol, NivelJerarquia, EsPrincipal, RequiereBaseLocal, RequiereAperturaCaja)
                SELECT
                    IdRol,
                    Clave,
                    NombreRol,
                    NivelJerarquia,
                    CAST(MAX(CAST(EsPrincipal AS INT)) AS BIT),
                    CAST(MAX(CAST(RequiereBaseLocal AS INT)) AS BIT),
                    CAST(MAX(CAST(RequiereAperturaCaja AS INT)) AS BIT)
                FROM JerarquiaRoles
                GROUP BY IdRol, Clave, NombreRol, NivelJerarquia
                OPTION (MAXRECURSION 20);

                SELECT
                    @RequiereBaseLocal = CAST(ISNULL(MAX(CAST(RequiereBaseLocal AS INT)), 0) AS BIT),
                    @RequiereAperturaCaja = CAST(ISNULL(MAX(CAST(RequiereAperturaCaja AS INT)), 0) AS BIT)
                FROM @RolesEfectivos;
            END;

            ;WITH OpcionesGlobales AS (
                SELECT O.IdOpcion, O.IdPadre, O.Clave, O.Tipo, O.Nombre, O.RutaApp, O.Icono, O.Orden, O.PlataformaPermitida
                FROM [VENTAS].[dbo].[SEG_OPCIONES_APK] AS O WITH (NOLOCK)
                WHERE O.IdPadre IS NULL
                  AND O.IsActivoGlobal = 1
                  AND O.VersionMinApk <= @VersionApp
                  AND (O.PlataformaPermitida = 'TODAS' OR @PlataformaNorm = 'TODAS' OR O.PlataformaPermitida = @PlataformaNorm)

                UNION ALL

                SELECT H.IdOpcion, H.IdPadre, H.Clave, H.Tipo, H.Nombre, H.RutaApp, H.Icono, H.Orden, H.PlataformaPermitida
                FROM [VENTAS].[dbo].[SEG_OPCIONES_APK] AS H WITH (NOLOCK)
                INNER JOIN OpcionesGlobales AS P ON P.IdOpcion = H.IdPadre
                WHERE H.IsActivoGlobal = 1
                  AND H.VersionMinApk <= @VersionApp
                  AND (H.PlataformaPermitida = 'TODAS' OR @PlataformaNorm = 'TODAS' OR H.PlataformaPermitida = @PlataformaNorm)
            ),
            PantallasUsuario AS (
                SELECT G.IdOpcion, G.IdPadre, G.Clave, G.Tipo, G.Nombre, G.RutaApp, G.Icono, G.Orden, G.PlataformaPermitida
                FROM OpcionesGlobales AS G
                LEFT JOIN [VENTAS].[dbo].[SEG_USUARIO_OPCIONES_APK] AS UO WITH (NOLOCK)
                    ON UO.CodigoUsuario COLLATE DATABASE_DEFAULT = @CodUsuario COLLATE DATABASE_DEFAULT
                   AND UO.IdOpcion = G.IdOpcion
                WHERE G.Tipo = 'PANTALLA'
                  AND (
                        @IsSuper = 1
                        OR UO.IsActivo = 1
                        OR (
                            UO.IdOpcion IS NULL
                            AND EXISTS (
                                SELECT 1
                                FROM [VENTAS].[dbo].[SEG_ROL_OPCIONES_APK] AS RO WITH (NOLOCK)
                                INNER JOIN @RolesEfectivos AS RE ON RE.IdRol = RO.IdRol
                                WHERE RO.IdOpcion = G.IdOpcion
                                  AND RO.IsActivo = 1
                            )
                        )
                  )
            ),
            AccionesUsuario AS (
                SELECT G.IdOpcion, G.IdPadre, G.Clave, G.Tipo, G.Nombre, G.RutaApp, G.Icono, G.Orden, G.PlataformaPermitida
                FROM OpcionesGlobales AS G
                INNER JOIN PantallasUsuario AS PU ON PU.IdOpcion = G.IdPadre
                LEFT JOIN [VENTAS].[dbo].[SEG_USUARIO_OPCIONES_APK] AS UO WITH (NOLOCK)
                    ON UO.CodigoUsuario COLLATE DATABASE_DEFAULT = @CodUsuario COLLATE DATABASE_DEFAULT
                   AND UO.IdOpcion = G.IdOpcion
                WHERE G.Tipo = 'ACCION'
                  AND (
                        @IsSuper = 1
                        OR UO.IsActivo = 1
                        OR (
                            UO.IdOpcion IS NULL
                            AND EXISTS (
                                SELECT 1
                                FROM [VENTAS].[dbo].[SEG_ROL_OPCIONES_APK] AS RO WITH (NOLOCK)
                                INNER JOIN @RolesEfectivos AS RE ON RE.IdRol = RO.IdRol
                                WHERE RO.IdOpcion = G.IdOpcion
                                  AND RO.IsActivo = 1
                            )
                        )
                  )
            ),
            RamasVisibles AS (
                SELECT IdOpcion, IdPadre, Clave, Tipo, Nombre, RutaApp, Icono, Orden, PlataformaPermitida
                FROM PantallasUsuario

                UNION ALL

                SELECT G.IdOpcion, G.IdPadre, G.Clave, G.Tipo, G.Nombre, G.RutaApp, G.Icono, G.Orden, G.PlataformaPermitida
                FROM OpcionesGlobales AS G
                INNER JOIN RamasVisibles AS R ON G.IdOpcion = R.IdPadre
            )
            INSERT INTO @OpcionesFinales (IdOpcion, IdPadre, Clave, Tipo, Nombre, RutaApp, Icono, Orden, PlataformaPermitida)
            SELECT DISTINCT IdOpcion, IdPadre, Clave, Tipo, Nombre, RutaApp, Icono, Orden, PlataformaPermitida
            FROM (
                SELECT * FROM RamasVisibles
                UNION ALL
                SELECT * FROM AccionesUsuario
            ) AS Final;

            IF NOT EXISTS (SELECT 1 FROM @OpcionesFinales WHERE Tipo = 'PANTALLA')
               AND @PlataformaNorm <> 'TODAS'
               AND @CodUsuario IS NOT NULL
            BEGIN
                ;WITH OpcionesOtrasPlataformas AS (
                    SELECT O.IdOpcion, O.IdPadre, O.Tipo, O.PlataformaPermitida
                    FROM [VENTAS].[dbo].[SEG_OPCIONES_APK] AS O WITH (NOLOCK)
                    WHERE O.IdPadre IS NULL
                      AND O.IsActivoGlobal = 1
                      AND O.VersionMinApk <= @VersionApp

                    UNION ALL

                    SELECT H.IdOpcion, H.IdPadre, H.Tipo, H.PlataformaPermitida
                    FROM [VENTAS].[dbo].[SEG_OPCIONES_APK] AS H WITH (NOLOCK)
                    INNER JOIN OpcionesOtrasPlataformas AS P ON P.IdOpcion = H.IdPadre
                    WHERE H.IsActivoGlobal = 1
                      AND H.VersionMinApk <= @VersionApp
                )
                SELECT TOP 1 @TieneOpcionesEnOtraPlataforma = 1
                FROM OpcionesOtrasPlataformas AS G
                LEFT JOIN [VENTAS].[dbo].[SEG_USUARIO_OPCIONES_APK] AS UO WITH (NOLOCK)
                    ON UO.CodigoUsuario COLLATE DATABASE_DEFAULT = @CodUsuario COLLATE DATABASE_DEFAULT
                   AND UO.IdOpcion = G.IdOpcion
                WHERE G.Tipo = 'PANTALLA'
                  AND G.PlataformaPermitida <> 'TODAS'
                  AND G.PlataformaPermitida <> @PlataformaNorm
                  AND (
                        @IsSuper = 1
                        OR UO.IsActivo = 1
                        OR (
                            UO.IdOpcion IS NULL
                            AND EXISTS (
                                SELECT 1
                                FROM [VENTAS].[dbo].[SEG_ROL_OPCIONES_APK] AS RO WITH (NOLOCK)
                                INNER JOIN @RolesEfectivos AS RE ON RE.IdRol = RO.IdRol
                                WHERE RO.IdOpcion = G.IdOpcion
                                  AND RO.IsActivo = 1
                            )
                        )
                  );
            END;

            SELECT TOP 1
                @ClaveOpcionInicial = F.Clave,
                @RutaInicialApp = LTRIM(RTRIM(ISNULL(F.RutaApp, '')))
            FROM @OpcionesFinales AS F
            INNER JOIN [VENTAS].[dbo].[SEG_ROLES_APK] AS R WITH (NOLOCK)
                ON R.IdRol = @IdRolUsuario
               AND R.IsActivo = 1
               AND R.IdOpcionInicial = F.IdOpcion
            WHERE F.Tipo = 'PANTALLA'
              AND NULLIF(LTRIM(RTRIM(ISNULL(F.RutaApp, ''))), '') IS NOT NULL;

            IF @RutaInicialApp = ''
            BEGIN
                SELECT TOP 1
                    @ClaveOpcionInicial = F.Clave,
                    @RutaInicialApp = LTRIM(RTRIM(ISNULL(F.RutaApp, '')))
                FROM @OpcionesFinales AS F
                WHERE F.Tipo = 'PANTALLA'
                  AND NULLIF(LTRIM(RTRIM(ISNULL(F.RutaApp, ''))), '') IS NOT NULL
                ORDER BY F.Orden ASC, F.Nombre ASC;
            END;

            SELECT TOP 1
                RTRIM(U.codusuario)                                                   AS CodigoUsuario,
                RTRIM(U.login_name)                                                   AS LoginUsuario,
                RTRIM(ISNULL(U.descripcion, U.login_name))                            AS NombreCompleto,
                RTRIM(ISNULL(U.[password], ''))                                       AS ClaveErp,
                RTRIM(ISNULL(U.localidad, ''))                                        AS Localidad,
                CAST(ISNULL(U.BS_ACTIVO, 0) AS BIT)                                   AS IsActivoErp,
                CAST(CASE WHEN PA.CodigoUsuario IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS TienePerfilApk,
                CAST(ISNULL(PA.IsActivo, 0) AS BIT)                                   AS IsActivoApk,
                CAST(ISNULL(PA.IsHuellaActiva, 0) AS BIT)                             AS IsHuellaActiva,
                CAST(ISNULL(PA.IsSuperUsuario, 0) AS BIT)                             AS IsSuperUsuario,
                CAST(ISNULL(PA.IsAccesoTodosDepositos, 0) AS BIT)                     AS IsAccesoTodosDepositos,
                ISNULL(PA.VersionPermisos, 1)                                         AS VersionPermisos,
                @IdSesionHuella                                                       AS IdSesionHuella,
                CASE WHEN R.IsActivo = 1 THEN R.IdRol ELSE NULL END                   AS IdRol,
                CASE WHEN R.IsActivo = 1 THEN RTRIM(R.Clave) ELSE '' END              AS ClaveRol,
                CASE WHEN R.IsActivo = 1 THEN RTRIM(R.Nombre) ELSE '' END             AS NombreRol,
                CASE WHEN R.IsActivo = 1 THEN R.NivelJerarquia ELSE 0 END             AS NivelJerarquiaRol,
                @ClaveOpcionInicial                                                   AS ClaveOpcionInicial,
                @RutaInicialApp                                                       AS RutaInicialApp,
                @TieneOpcionesEnOtraPlataforma                                        AS TieneOpcionesEnOtraPlataforma,
                @RequiereBaseLocal                                                    AS RequiereBaseLocal,
                @RequiereAperturaCaja                                                 AS RequiereAperturaCaja
            FROM [VAD10].[dbo].[MA_USUARIOS] AS U WITH (NOLOCK)
            LEFT JOIN [VENTAS].[dbo].[SEG_USUARIO_APK] AS PA WITH (NOLOCK)
                ON PA.CodigoUsuario COLLATE DATABASE_DEFAULT = @CodUsuario COLLATE DATABASE_DEFAULT
            LEFT JOIN [VENTAS].[dbo].[SEG_ROLES_APK] AS R WITH (NOLOCK)
                ON R.IdRol = PA.IdRol
            WHERE U.codusuario COLLATE DATABASE_DEFAULT = @CodUsuario COLLATE DATABASE_DEFAULT;

            SELECT IdOpcion, IdPadre, Clave, Tipo, Nombre, RutaApp, Icono, Orden, PlataformaPermitida
            FROM @OpcionesFinales
            ORDER BY Orden ASC, Nombre ASC;

            SELECT CodigoDeposito
            FROM [VENTAS].[dbo].[SEG_USUARIO_DEPOSITOS_APK] WITH (NOLOCK)
            WHERE CodigoUsuario COLLATE DATABASE_DEFAULT = @CodUsuario COLLATE DATABASE_DEFAULT;

            SELECT IdRol, Clave, NombreRol, NivelJerarquia, EsPrincipal
            FROM @RolesEfectivos
            ORDER BY EsPrincipal DESC, NivelJerarquia DESC, NombreRol ASC;"

        Public Function ConsultaBuscarUsuarioPorLoginAsync(Conn As SqlConnection,
                                                           Transaccion As SqlTransaction,
                                                           Usuario As String,
                                                           VersionApp As Integer,
                                                           Plataforma As String,
                                                           Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete)) Implements IInicioSesionConsultaSql.ConsultaBuscarUsuarioPorLoginAsync

            Return EjecutarConsultaAsync(Of ResultadoLoginPaquete)(Async Function()
                                                                       Dim Consulta As String = "DECLARE @LoginEntrada   VARCHAR(60) = RTRIM(LTRIM(@Usuario));
                DECLARE @CodUsuario     VARCHAR(30) = NULL;
                DECLARE @IdSesionHuella BIGINT      = NULL;

                SELECT TOP 1 @CodUsuario = RTRIM(U.codusuario)
                FROM [VAD10].[dbo].[MA_USUARIOS] AS U WITH (NOLOCK)
                WHERE U.login_name COLLATE DATABASE_DEFAULT = @LoginEntrada COLLATE DATABASE_DEFAULT
                   OR U.codusuario COLLATE DATABASE_DEFAULT  = @LoginEntrada COLLATE DATABASE_DEFAULT;" & BloqueSqlCargaSesion
                                                                       Dim Parametros As New DynamicParameters()
                                                                       Parametros.Add("@Usuario", Usuario, DbType.AnsiString, size:=60)
                                                                       Parametros.Add("@VersionApp", VersionApp, DbType.Int32)
                                                                       Parametros.Add("@Plataforma", If(String.IsNullOrWhiteSpace(Plataforma), OpcionesApk.PlataformaTodas, Plataforma.Trim().ToUpperInvariant()), DbType.AnsiString, size:=15)
                                                                       Dim Comando = New CommandDefinition(Consulta, Parametros, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)
                                                                       Using Multi = Await Conn.QueryMultipleAsync(Comando).ConfigureAwait(False)
                                                                           Dim UsuarioDb = Await Multi.ReadFirstOrDefaultAsync(Of UsuarioLoginDb)().ConfigureAwait(False)
                                                                           Dim Opciones = (Await Multi.ReadAsync(Of OpcionMenu)().ConfigureAwait(False)).ToList()
                                                                           Dim Depositos = (Await Multi.ReadAsync(Of String)().ConfigureAwait(False)).ToList()
                                                                           Dim Roles = (Await Multi.ReadAsync(Of RolUsuario)().ConfigureAwait(False)).ToList()
                                                                           Dim Paquete = New ResultadoLoginPaquete With {
                                                                               .Usuario = UsuarioDb,
                                                                               .Opciones = Opciones,
                                                                               .Depositos = Depositos,
                                                                               .RolUsuario = Roles
                                                                           }
                                                                           Return ResultadoSql(Of ResultadoLoginPaquete).Exito(Paquete)
                                                                       End Using
                                                                   End Function)
        End Function

        Public Function ConsultaBuscarUsuarioPorHuellaAsync(Conn As SqlConnection,
                                                            Transaccion As SqlTransaction,
                                                            TokenHash() As Byte,
                                                            IdDispositivo As String,
                                                            VersionApp As Integer,
                                                            Plataforma As String,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete)) Implements IInicioSesionConsultaSql.ConsultaBuscarUsuarioPorHuellaAsync
            Return EjecutarConsultaAsync(Of ResultadoLoginPaquete)(Async Function()
                                                                       Dim Consulta As String = "DECLARE @CodUsuario     VARCHAR(30) = NULL;
                DECLARE @IdSesionHuella BIGINT      = NULL;

                SELECT TOP 1
                    @IdSesionHuella = S.IdSesion,
                    @CodUsuario     = S.CodigoUsuario
                FROM [VENTAS].[dbo].[SEG_SESIONES_HUELLA_APK] AS S WITH (NOLOCK)
                WHERE S.TokenHash = @TokenHash
                  AND S.IdDispositivo = @IdDispositivo
                  AND S.Estado = 'ACTIVO'
                  AND S.FechaExpiracion > SYSDATETIME();" & BloqueSqlCargaSesion
                                                                       Dim Parametros As New DynamicParameters()
                                                                       Parametros.Add("@TokenHash", TokenHash, DbType.Binary, size:=32)
                                                                       Parametros.Add("@IdDispositivo", IdDispositivo, DbType.String, size:=100)
                                                                       Parametros.Add("@VersionApp", VersionApp, DbType.Int32)
                                                                       Parametros.Add("@Plataforma", If(String.IsNullOrWhiteSpace(Plataforma), OpcionesApk.PlataformaTodas, Plataforma.Trim().ToUpperInvariant()), DbType.AnsiString, size:=15)
                                                                       Dim Comando = New CommandDefinition(Consulta, Parametros, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)
                                                                       Using Multi = Await Conn.QueryMultipleAsync(Comando).ConfigureAwait(False)
                                                                           Dim UsuarioDb = Await Multi.ReadFirstOrDefaultAsync(Of UsuarioLoginDb)().ConfigureAwait(False)
                                                                           Dim Opciones = (Await Multi.ReadAsync(Of OpcionMenu)().ConfigureAwait(False)).ToList()
                                                                           Dim Depositos = (Await Multi.ReadAsync(Of String)().ConfigureAwait(False)).ToList()
                                                                           Dim Roles = (Await Multi.ReadAsync(Of RolUsuario)().ConfigureAwait(False)).ToList()
                                                                           Dim Paquete = New ResultadoLoginPaquete With {
                                                                               .Usuario = UsuarioDb,
                                                                               .Opciones = Opciones,
                                                                               .Depositos = Depositos,
                                                                               .RolUsuario = Roles
                                                                           }
                                                                           Return ResultadoSql(Of ResultadoLoginPaquete).Exito(Paquete)
                                                                       End Using
                                                                   End Function)
        End Function

        Public Function ConsultaRegistrarSesionHuellaAsync(Conn As SqlConnection,
                                                           Transaccion As SqlTransaction,
                                                           Datos As DatosRegistrarHuella,
                                                           Cts As CancellationToken) As Task(Of ResultadoSql) Implements IInicioSesionConsultaSql.ConsultaRegistrarSesionHuellaAsync
            Return EjecutarConsultaAsync(Async Function()
                                             Dim Consulta As String = "UPDATE [VENTAS].[dbo].[SEG_SESIONES_HUELLA_APK]
                                                 SET Estado = 'REVOCADO',
                                                     FechaExpiracion = SYSDATETIME()
                                                 WHERE CodigoUsuario = @CodigoUsuario
                                                   AND IdDispositivo = @IdDispositivo
                                                   AND Estado = 'ACTIVO';

                                                 INSERT INTO [VENTAS].[dbo].[SEG_SESIONES_HUELLA_APK] (
                                                     CodigoUsuario,
                                                     IdDispositivo,
                                                     NombreDispositivo,
                                                     TokenHash,
                                                     FechaCreacion,
                                                     FechaExpiracion,
                                                     UltimoUso,
                                                     Estado
                                                 )
                                                 VALUES (
                                                     @CodigoUsuario,
                                                     @IdDispositivo,
                                                     @NombreDispositivo,
                                                     @TokenHash,
                                                     SYSDATETIME(),
                                                     DATEADD(DAY, @DiasVigencia, SYSDATETIME()),
                                                     SYSDATETIME(),
                                                     'ACTIVO'
                                                 );"
                                             Dim Parametros As New DynamicParameters()
                                             Parametros.Add("@CodigoUsuario", Datos.CodigoUsuario, DbType.AnsiString, size:=30)
                                             Parametros.Add("@IdDispositivo", Datos.IdDispositivo, DbType.String, size:=100)
                                             Parametros.Add("@NombreDispositivo", Datos.NombreDispositivo, DbType.String, size:=120)
                                             Parametros.Add("@TokenHash", Datos.TokenHash, DbType.Binary, size:=32)
                                             Parametros.Add("@DiasVigencia", Datos.DiasVigencia, DbType.Int32)
                                             Dim Comando = New CommandDefinition(Consulta, Parametros, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)
                                             Dim FilasAfectadas = Await Conn.ExecuteAsync(Comando).ConfigureAwait(False)
                                             If FilasAfectadas < 1 Then
                                                 Return ResultadoSql.Fallo("Error al actualizar los registros en la base de datos")
                                             End If
                                             Return ResultadoSql.Exito
                                         End Function)
        End Function

        Public Function ConsultaActualizarUltimoUsoHuellaAsync(Conn As SqlConnection, Transaccion As SqlTransaction, IdSesion As Long, DiasVigencia As Integer, Cts As CancellationToken) As Task(Of ResultadoSql) Implements IInicioSesionConsultaSql.ConsultaActualizarUltimoUsoHuellaAsync
            Return EjecutarConsultaAsync(Async Function()
                                             If IdSesion <= 0 Then
                                                 Return ResultadoSql.Fallo("El ID de Sesion no es valido o no existe en la base de datos")
                                             End If
                                             Dim Consulta As String = "UPDATE [VENTAS].[dbo].[SEG_SESIONES_HUELLA_APK]
                                                 SET UltimoUso = SYSDATETIME(),
                                                     FechaExpiracion = DATEADD(DAY, @DiasVigencia, SYSDATETIME())
                                                 WHERE IdSesion = @IdSesion
                                                   AND Estado = 'ACTIVO'"
                                             Dim Parametros As New DynamicParameters
                                             Parametros.Add("@IdSesion", IdSesion, DbType.Int64)
                                             Parametros.Add("@DiasVigencia", DiasVigencia, DbType.Int32)
                                             Dim Comando = New CommandDefinition(Consulta, Parametros, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)
                                             Dim FilasAfectadas = Await Conn.ExecuteAsync(Comando).ConfigureAwait(False)
                                             If FilasAfectadas < 1 Then
                                                 Return ResultadoSql.Fallo("No se encontró una sesión activa para actualizar el último uso.")
                                             End If
                                             Return ResultadoSql.Exito
                                         End Function)
        End Function

        Public Function ConsultaRevocarHuellaDispositivoAsync(Conn As SqlConnection, Transaccion As SqlTransaction, IdDispositivo As String, Cts As CancellationToken) As Task(Of ResultadoSql) Implements IInicioSesionConsultaSql.ConsultaRevocarHuellaDispositivoAsync
            Return EjecutarConsultaAsync(Async Function()
                                             If String.IsNullOrWhiteSpace(IdDispositivo) Then
                                                 Return ResultadoSql.Fallo("El identificador del dispositivo no es válido.")
                                             End If

                                             Dim Consulta As String = "UPDATE [VENTAS].[dbo].[SEG_SESIONES_HUELLA_APK]
                                                 SET Estado = 'REVOCADO',
                                                     FechaExpiracion = SYSDATETIME()
                                                 WHERE IdDispositivo = @IdDispositivo
                                                   AND Estado = 'ACTIVO'"

                                             Dim Parametros As New DynamicParameters()
                                             Parametros.Add("@IdDispositivo", IdDispositivo.Trim(), DbType.String, size:=100)

                                             Dim Comando = New CommandDefinition(Consulta, Parametros, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)
                                             Await Conn.ExecuteAsync(Comando).ConfigureAwait(False)

                                             Return ResultadoSql.Exito
                                         End Function)
        End Function

        Public Function ConsultaRegistrarAuditoriaAsync(Conn As SqlConnection, Transaccion As SqlTransaction, Datos As DatosAuditoriaAcceso, Cts As CancellationToken) As Task(Of ResultadoSql) Implements IInicioSesionConsultaSql.ConsultaRegistrarAuditoriaAsync
            Return EjecutarConsultaAsync(Async Function()
                                             If Datos Is Nothing Then
                                                 Return ResultadoSql.Fallo("Los datos de auditoría son obligatorios.")
                                             End If

                                             Dim Consulta As String = "INSERT INTO [VENTAS].[dbo].[SEG_AUDITORIA_ACCESO_APK] (
                                                     CodigoUsuario,
                                                     UsuarioIntentado,
                                                     Metodo,
                                                     Resultado,
                                                     IdDispositivo,
                                                     NombreDispositivo,
                                                     FechaHora
                                                 )
                                                 VALUES (
                                                     @CodigoUsuario,
                                                     @UsuarioIntentado,
                                                     @Metodo,
                                                     @Resultado,
                                                     @IdDispositivo,
                                                     @NombreDispositivo,
                                                     SYSDATETIME()
                                                 );"

                                             Dim CodigoUsuarioParam As Object = If(String.IsNullOrWhiteSpace(Datos.CodigoUsuario),
                                                                                   CObj(DBNull.Value),
                                                                                   CObj(Datos.CodigoUsuario.Trim()))

                                             Dim Parametros As New DynamicParameters()
                                             Parametros.Add("@CodigoUsuario", CodigoUsuarioParam, DbType.AnsiString, size:=30)
                                             Parametros.Add("@UsuarioIntentado", Datos.UsuarioIntentado, DbType.String, size:=60)
                                             Parametros.Add("@Metodo", Datos.Metodo, DbType.AnsiString, size:=30)
                                             Parametros.Add("@Resultado", Datos.Resultado, DbType.String, size:=100)
                                             Parametros.Add("@IdDispositivo", Datos.IdDispositivo, DbType.String, size:=100)
                                             Parametros.Add("@NombreDispositivo", Datos.NombreDispositivo, DbType.String, size:=120)

                                             Dim Comando = New CommandDefinition(Consulta, Parametros, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)
                                             Dim FilasAfectadas = Await Conn.ExecuteAsync(Comando).ConfigureAwait(False)

                                             If FilasAfectadas < 1 Then
                                                 Return ResultadoSql.Fallo("No se pudo registrar el evento de auditoría.")
                                             End If

                                             Return ResultadoSql.Exito
                                         End Function)
        End Function

        Public Function ConsultaActualizarUltimoAccesoAsync(Conn As SqlConnection, Transaccion As SqlTransaction, CodigoUsuario As String, Cts As CancellationToken) As Task(Of ResultadoSql) Implements IInicioSesionConsultaSql.ConsultaActualizarUltimoAccesoAsync
            Return EjecutarConsultaAsync(Async Function()
                                             If String.IsNullOrWhiteSpace(CodigoUsuario) Then
                                                 Return ResultadoSql.Fallo("El código de usuario es obligatorio.")
                                             End If

                                             Dim Consulta As String = "UPDATE [VENTAS].[dbo].[SEG_USUARIO_APK]
                                                 SET UltimoAcceso = SYSDATETIME()
                                                 WHERE CodigoUsuario COLLATE DATABASE_DEFAULT = @CodigoUsuario COLLATE DATABASE_DEFAULT;"

                                             Dim Parametros As New DynamicParameters()
                                             Parametros.Add("@CodigoUsuario", CodigoUsuario.Trim(), DbType.AnsiString, size:=30)

                                             Dim Comando = New CommandDefinition(Consulta, Parametros, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)
                                             Await Conn.ExecuteAsync(Comando).ConfigureAwait(False)

                                             Return ResultadoSql.Exito
                                         End Function)
        End Function
    End Class
End Namespace