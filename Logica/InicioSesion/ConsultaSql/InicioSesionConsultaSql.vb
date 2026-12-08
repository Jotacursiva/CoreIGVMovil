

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


        Private Const BloqueSqlCargaSesion As String = "DECLARE @IsSuper BIT = 0;

            SELECT @IsSuper = ISNULL(IsSuperUsuario, 0)
            FROM [VENTAS].[dbo].[SEG_USUARIO_APK] WITH (NOLOCK)
            WHERE CodigoUsuario = @CodUsuario;

            -- RESULTADO 1: Ficha combinada ERP + Perfil APK
            SELECT TOP 1
                RTRIM(U.codusuario)                         AS CodigoUsuario,
                RTRIM(U.login_name)                         AS LoginUsuario,
                RTRIM(ISNULL(U.descripcion, U.login_name))  AS NombreCompleto,
                RTRIM(ISNULL(U.[password], ''))             AS ClaveErp,
                RTRIM(ISNULL(U.localidad, ''))              AS Localidad,
                CAST(ISNULL(U.BS_ACTIVO, 0) AS BIT)         AS IsActivoErp,
                CAST(CASE WHEN PA.CodigoUsuario IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS TienePerfilApk,
                CAST(ISNULL(PA.IsActivo, 0) AS BIT)                                   AS IsActivoApk,
                CAST(ISNULL(PA.IsHuellaActiva, 0) AS BIT)                             AS IsHuellaActiva,
                CAST(ISNULL(PA.IsSuperUsuario, 0) AS BIT)                             AS IsSuperUsuario,
                CAST(ISNULL(PA.IsAccesoTodosDepositos, 0) AS BIT)                     AS IsAccesoTodosDepositos,
                ISNULL(PA.VersionPermisos, 1)                                         AS VersionPermisos,
                @IdSesionHuella                                                       AS IdSesionHuella
            FROM [VAD10].[dbo].[MA_USUARIOS] AS U WITH (NOLOCK)
            LEFT JOIN [VENTAS].[dbo].[SEG_USUARIO_APK] AS PA WITH (NOLOCK)
                ON PA.CodigoUsuario = @CodUsuario
            WHERE U.codusuario = @CodUsuario;

            -- RESULTADO 2: Árbol dinámico de opciones activas para el usuario
            WITH OpcionesGlobales AS (
                SELECT O.IdOpcion, O.IdPadre, O.Clave, O.Tipo, O.Nombre, O.RutaApp, O.Icono, O.Orden
                FROM [VENTAS].[dbo].[SEG_OPCIONES_APK] AS O WITH (NOLOCK)
                WHERE O.IdPadre IS NULL
                  AND O.IsActivoGlobal = 1
                  AND O.VersionMinApk <= @VersionApp

                UNION ALL

                SELECT H.IdOpcion, H.IdPadre, H.Clave, H.Tipo, H.Nombre, H.RutaApp, H.Icono, H.Orden
                FROM [VENTAS].[dbo].[SEG_OPCIONES_APK] AS H WITH (NOLOCK)
                INNER JOIN OpcionesGlobales AS P ON P.IdOpcion = H.IdPadre
                WHERE H.IsActivoGlobal = 1
                  AND H.VersionMinApk <= @VersionApp
            ),
            PantallasUsuario AS (
                SELECT G.*
                FROM OpcionesGlobales AS G
                WHERE G.Tipo = 'PANTALLA'
                  AND (
                        @IsSuper = 1
                        OR EXISTS (
                            SELECT 1
                            FROM [VENTAS].[dbo].[SEG_USUARIO_OPCIONES_APK] AS UO WITH (NOLOCK)
                            WHERE UO.CodigoUsuario = @CodUsuario
                              AND UO.IdOpcion = G.IdOpcion
                              AND UO.IsActivo = 1
                        )
                  )
            ),
            AccionesUsuario AS (
                SELECT G.*
                FROM OpcionesGlobales AS G
                INNER JOIN PantallasUsuario AS PU ON PU.IdOpcion = G.IdPadre
                WHERE G.Tipo = 'ACCION'
                  AND (
                        @IsSuper = 1
                        OR EXISTS (
                            SELECT 1
                            FROM [VENTAS].[dbo].[SEG_USUARIO_OPCIONES_APK] AS UO WITH (NOLOCK)
                            WHERE UO.CodigoUsuario = @CodUsuario
                              AND UO.IdOpcion = G.IdOpcion
                              AND UO.IsActivo = 1
                        )
                  )
            ),
            RamasVisibles AS (
                SELECT IdOpcion, IdPadre, Clave, Tipo, Nombre, RutaApp, Icono, Orden
                FROM PantallasUsuario

                UNION ALL

                SELECT G.IdOpcion, G.IdPadre, G.Clave, G.Tipo, G.Nombre, G.RutaApp, G.Icono, G.Orden
                FROM OpcionesGlobales AS G
                INNER JOIN RamasVisibles AS R ON G.IdOpcion = R.IdPadre
            )
            SELECT DISTINCT IdOpcion, IdPadre, Clave, Tipo, Nombre, RutaApp, Icono, Orden
            FROM (
                SELECT * FROM RamasVisibles
                UNION ALL
                SELECT * FROM AccionesUsuario
            ) AS Final
            ORDER BY Orden ASC, Nombre ASC;

            -- RESULTADO 3: Depósitos autorizados
            SELECT CodigoDeposito
            FROM [VENTAS].[dbo].[SEG_USUARIO_DEPOSITOS_APK] WITH (NOLOCK)
            WHERE CodigoUsuario = @CodUsuario;"





        Public Function ConsultaBuscarUsuarioPorLoginAsync(Conn As SqlConnection,
                                                           Transaccion As SqlTransaction,
                                                           Usuario As String,
                                                           VersionApp As Integer,
                                                           Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete)) Implements IInicioSesionConsultaSql.ConsultaBuscarUsuarioPorLoginAsync

            Return EjecutarConsultaAsync(Of ResultadoLoginPaquete)(Async Function()
                                                                       Dim Consulta As String = "DECLARE @LoginEntrada   VARCHAR(60) = RTRIM(LTRIM(@Usuario));
                DECLARE @CodUsuario     VARCHAR(30) = NULL;
                DECLARE @IdSesionHuella BIGINT      = NULL;

SELECT TOP 1 @CodUsuario = RTRIM(U.codusuario)
                FROM [VAD10].[dbo].[MA_USUARIOS] AS U WITH (NOLOCK)
                WHERE U.login_name = @LoginEntrada
                   OR U.codusuario = @LoginEntrada;" & BloqueSqlCargaSesion
                                                                       Dim Parametros As New DynamicParameters()
                                                                       Parametros.Add("@Usuario", Usuario, DbType.AnsiString, size:=60)
                                                                       Parametros.Add("@VersionApp", VersionApp, DbType.Int32)
                                                                       Dim Comando = New CommandDefinition(Consulta, Parametros, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)
                                                                       Using Multi = Await Conn.QueryMultipleAsync(Comando).ConfigureAwait(False)
                                                                           Dim UsuarioDb = Await Multi.ReadFirstOrDefaultAsync(Of UsuarioLoginDb)().ConfigureAwait(False)
                                                                           If UsuarioDb Is Nothing Then Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no existe o no esta configurado en la base de datos. Comuniquese con administración.")
                                                                           Dim Opciones = (Await Multi.ReadAsync(Of OpcionMenu)().ConfigureAwait(False)).ToList()
                                                                           If Opciones.Count = 0 Then Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no tiene opciones configuradas en el sistema. Comuniquese con administración.")
                                                                           Dim Depositos = (Await Multi.ReadAsync(Of String)().ConfigureAwait(False)).ToList()
                                                                           If Depositos.Count = 0 Then Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no tiene ningún deposito asignado por defecto. Comuniquese con administración.")
                                                                           Dim Paquete = New ResultadoLoginPaquete With {
                                                                           .Usuario = UsuarioDb,
                                                                           .Opciones = Opciones,
                                                                           .Depositos = Depositos}
                                                                           Return ResultadoSql(Of ResultadoLoginPaquete).Exito(Paquete)
                                                                       End Using
                                                                   End Function)
        End Function

        Public Function ConsultaBuscarUsuarioPorHuellaAsync(Conn As SqlConnection,
                                                            Transaccion As SqlTransaction,
                                                            TokenHash() As Byte,
                                                            IdDispositivo As String,
                                                            VersionApp As Integer,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoLoginPaquete)) Implements IInicioSesionConsultaSql.ConsultaBuscarUsuarioPorHuellaAsync
            Return EjecutarConsultaAsync(Of ResultadoLoginPaquete)(Async Function()
                                                                       Dim Consulta As String = "DECLARE @CodUsuario     VARCHAR(30) = NULL;
DECLARE @IdSesionHuella BIGINT      = NULL;
                -- Usa tu índice IX_SEG_SESIONES_HUELLA_APK_Token en 0 ms
                SELECT TOP 1
                    @IdSesionHuella = S.IdSesion,
                    @CodUsuario     = S.CodigoUsuario
                FROM [VENTAS].[dbo].[SEG_SESIONES_HUELLA_APK] AS S WITH (NOLOCK)
                WHERE S.TokenHash = @TokenHash
                  AND S.IdDispositivo = @IdDispositivo
                  AND S.Estado = 'ACTIVO'
                  AND S.FechaExpiracion > SYSDATETIME();" & BloqueSqlCargaSesion
                                                                       Dim Parametros As New DynamicParameters()
                                                                       Parametros.Add("@TokenHash", TokenHash, DbType.Byte, size:=32)
                                                                       Parametros.Add("@IdDispositivo", IdDispositivo, DbType.String, size:=100)
                                                                       Parametros.Add("@VersionApp", VersionApp, DbType.Int32)
                                                                       Dim Comando = New CommandDefinition(Consulta, Parametros, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)
                                                                       Using Multi = Await Conn.QueryMultipleAsync(Comando).ConfigureAwait(False)
                                                                           Dim UsuarioDb = Await Multi.ReadFirstOrDefaultAsync(Of UsuarioLoginDb)().ConfigureAwait(False)
                                                                           If UsuarioDb Is Nothing Then Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no existe o no esta configurado en la base de datos. Comuniquese con administración.")
                                                                           Dim Opciones = (Await Multi.ReadAsync(Of OpcionMenu)().ConfigureAwait(False)).ToList()
                                                                           If Opciones.Count = 0 Then Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no tiene opciones configuradas en el sistema. Comuniquese con administración.")
                                                                           Dim Depositos = (Await Multi.ReadAsync(Of String)().ConfigureAwait(False)).ToList()
                                                                           If Depositos.Count = 0 Then Return ResultadoSql(Of ResultadoLoginPaquete).Fallo("El usuario no tiene ningún deposito asignado por defecto. Comuniquese con administración.")
                                                                           Dim Paquete = New ResultadoLoginPaquete With {
                                                                           .Usuario = UsuarioDb,
                                                                           .Opciones = Opciones,
                                                                           .Depositos = Depositos}
                                                                           Return ResultadoSql(Of ResultadoLoginPaquete).Exito(Paquete)
                                                                       End Using
                                                                   End Function)
        End Function

        Public Function ConsultaRegistrarSesionHuellaAsync(Conn As SqlConnection,
                                                           Transaccion As SqlTransaction,
                                                           Datos As DatosRegistrarHuella,
                                                           Cts As CancellationToken) As Task(Of ResultadoSql) Implements IInicioSesionConsultaSql.ConsultaRegistrarSesionHuellaAsync
            Return EjecutarConsultaAsync(Async Function()
                                             Dim Consulta As String = " Update [VENTAS].[dbo].[SEG_SESIONES_HUELLA_APK]
  set Estado = 'REVOCADO',
  FechaExpiracion = SYSDATETIME()
  Where CodigoUsuario = @CodigoUsuario
  and IdDispositivo = @IdDispositivo
  and Estado = 'ACTIVO';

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

                                             Dim SqlTexto As String = "INSERT INTO [VENTAS].[dbo].[SEG_AUDITORIA_ACCESO_APK] (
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

                                             Dim Comando = New CommandDefinition(SqlTexto, Parametros, Transaccion, commandType:=CommandType.Text, cancellationToken:=Cts)
                                             Dim FilasAfectadas = Await Conn.ExecuteAsync(Comando).ConfigureAwait(False)

                                             If FilasAfectadas < 1 Then
                                                 Return ResultadoSql.Fallo("No se pudo registrar el evento de auditoría.")
                                             End If

                                             Return ResultadoSql.Exito
                                         End Function)
        End Function
    End Class



End Namespace


