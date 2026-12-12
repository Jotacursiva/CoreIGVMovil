Imports System.Diagnostics
Imports System.Linq
Imports System.Threading
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.SincronizacionLocalModels
Imports Microsoft.Data.SqlClient

Namespace Logica

    Public Class SincronizacionLocalServicio
        Implements ISincronizacionLocalServicio

        Private ReadOnly _fabricaConexion As IFabricaConexion
        Private ReadOnly _catalogoTablas As ICatalogoTablasSincronizacion
        Private ReadOnly _consultaSql As ISincronizacionLocalConsultaSql

        Public Sub New(FabricaConexion As IFabricaConexion,
                       CatalogoTablas As ICatalogoTablasSincronizacion,
                       ConsultaSql As ISincronizacionLocalConsultaSql)
            _fabricaConexion = FabricaConexion
            _catalogoTablas = CatalogoTablas
            _consultaSql = ConsultaSql
        End Sub

        Public Function SincronizarBaseLocalAsync(AlReportarProgreso As Action(Of ProgresoSincronizacion),
                                                  Cts As CancellationToken) As Task(Of ResultadoSql(Of ResumenSincronizacionLocal)) Implements ISincronizacionLocalServicio.SincronizarBaseLocalAsync
            Return SincronizarBaseLocalAsync(Nothing, AlReportarProgreso, Cts)
        End Function

        Public Async Function SincronizarBaseLocalAsync(Opciones As OpcionesSincronizacion,
                                                        AlReportarProgreso As Action(Of ProgresoSincronizacion),
                                                        Cts As CancellationToken) As Task(Of ResultadoSql(Of ResumenSincronizacionLocal)) Implements ISincronizacionLocalServicio.SincronizarBaseLocalAsync
            Dim tablasCatalogo = _catalogoTablas.ObtenerTablasActivas()
            Dim resumen As New ResumenSincronizacionLocal()

            If tablasCatalogo Is Nothing OrElse tablasCatalogo.Count = 0 Then
                Return ResultadoSql(Of ResumenSincronizacionLocal).Exito(resumen)
            End If

            Dim tablasResueltas = ResolverDefiniciones(tablasCatalogo, Opciones)
            If tablasResueltas.Count = 0 Then
                Return ResultadoSql(Of ResumenSincronizacionLocal).Exito(resumen)
            End If

            Dim cronometroTotal As Stopwatch = Stopwatch.StartNew()
            Dim totalTablas As Integer = tablasResueltas.Count
            Dim conexionesOrigen As New Dictionary(Of TipoBaseDatos, SqlConnection)()
            Dim indiceGlobal As Integer = 0

            ReportarProgreso(AlReportarProgreso, New ProgresoSincronizacion With {
                .IndiceTablaActual = 0,
                .TotalTablas = totalTablas,
                .MensajePrincipal = "Conectando con las bases de datos...",
                .Detalle = "Preparando sincronización inicial",
                .PorcentajeGlobal = 0.02
            })

            Try
                Dim gruposPorDestino = tablasResueltas.GroupBy(Function(t) t.TipoBaseDestino).ToList()

                For Each grupo In gruposPorDestino
                    Dim tipoDestino As TipoBaseDatos = grupo.Key

                    Using connDestino As SqlConnection = _fabricaConexion.CrearConexion(tipoDestino)
                        Await connDestino.OpenAsync(Cts).ConfigureAwait(False)

                        Using transaccionDestino As SqlTransaction = connDestino.BeginTransaction()
                            Try
                                For Each definicion In grupo
                                    Cts.ThrowIfCancellationRequested()

                                    Dim indiceActualCero As Integer = indiceGlobal
                                    indiceGlobal += 1
                                    Dim indiceVisual As Integer = indiceGlobal
                                    Dim basePorcentaje As Double = CDbl(indiceActualCero) / CDbl(totalTablas)
                                    Dim pesoTabla As Double = 1.0 / CDbl(totalTablas)
                                    Dim cronometroTabla As Stopwatch = Stopwatch.StartNew()

                                    ReportarProgreso(AlReportarProgreso, New ProgresoSincronizacion With {
                                        .IndiceTablaActual = indiceVisual,
                                        .TotalTablas = totalTablas,
                                        .NombreTablaActual = definicion.NombreAmigable,
                                        .MensajePrincipal = $"Sincronizando {definicion.NombreAmigable} ({indiceVisual}/{totalTablas})...",
                                        .Detalle = "Verificando estructura de tablas...",
                                        .PorcentajeGlobal = Math.Max(0.03, basePorcentaje)
                                    })

                                    Dim connOrigen = Await ObtenerOAbrirConexionOrigenAsync(conexionesOrigen, definicion.TipoBaseOrigen, Cts).ConfigureAwait(False)

                                    If EsMismaTablaYBase(connOrigen, connDestino, definicion) Then
                                        transaccionDestino.Rollback()
                                        Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo($"La tabla origen y destino para '{definicion.NombreAmigable}' apuntan exactamente a la misma base de datos.")
                                    End If

                                    Dim resColsOrigen = Await _consultaSql.ObtenerColumnasTablaAsync(connOrigen, Nothing, definicion.TablaOrigen, Cts).ConfigureAwait(False)
                                    If Not resColsOrigen.Exitoso OrElse resColsOrigen.Datos Is Nothing OrElse resColsOrigen.Datos.Count = 0 Then
                                        transaccionDestino.Rollback()
                                        Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo(
                                            If(String.IsNullOrWhiteSpace(resColsOrigen.MensajeError),
                                               $"No se encontró la tabla origen '{definicion.TablaOrigen}' en '{definicion.TipoBaseOrigen}'.",
                                               resColsOrigen.MensajeError))
                                    End If

                                    Dim resColsDestino = Await _consultaSql.ObtenerColumnasTablaAsync(connDestino, transaccionDestino, definicion.TablaDestino, Cts).ConfigureAwait(False)
                                    If Not resColsDestino.Exitoso OrElse resColsDestino.Datos Is Nothing OrElse resColsDestino.Datos.Count = 0 Then
                                        transaccionDestino.Rollback()
                                        Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo(
                                            If(String.IsNullOrWhiteSpace(resColsDestino.MensajeError),
                                               $"La tabla destino '{definicion.TablaDestino}' no existe en '{definicion.TipoBaseDestino}'.",
                                               resColsDestino.MensajeError))
                                    End If

                                    Dim columnasComunes = ResolverColumnasComunes(resColsOrigen.Datos, resColsDestino.Datos, definicion)
                                    If columnasComunes.Count = 0 Then
                                        transaccionDestino.Rollback()
                                        Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo($"No hay columnas coincidentes entre '{definicion.TablaOrigen}' y '{definicion.TablaDestino}'.")
                                    End If

                                    Dim resConteo = Await _consultaSql.ContarRegistrosOrigenAsync(connOrigen, definicion, Cts).ConfigureAwait(False)
                                    If Not resConteo.Exitoso Then
                                        transaccionDestino.Rollback()
                                        Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo(
                                            If(String.IsNullOrWhiteSpace(resConteo.MensajeError),
                                               $"No se pudo contar los registros de '{definicion.NombreAmigable}'.",
                                               resConteo.MensajeError))
                                    End If

                                    Dim totalRegistrosTabla As Long = resConteo.Datos

                                    ReportarProgreso(AlReportarProgreso, New ProgresoSincronizacion With {
                                        .IndiceTablaActual = indiceVisual,
                                        .TotalTablas = totalTablas,
                                        .NombreTablaActual = definicion.NombreAmigable,
                                        .MensajePrincipal = $"Sincronizando {definicion.NombreAmigable} ({indiceVisual}/{totalTablas})...",
                                        .Detalle = If(totalRegistrosTabla > 0,
                                                      $"0 de {totalRegistrosTabla:N0} registros",
                                                      "Tabla sin registros por copiar"),
                                        .RegistrosCopiadosTabla = 0,
                                        .TotalRegistrosTabla = totalRegistrosTabla,
                                        .PorcentajeGlobal = basePorcentaje + (pesoTabla * 0.05)
                                    })

                                    Dim resCopia = Await _consultaSql.CopiarTablaEnLoteAsync(
                                        connOrigen,
                                        connDestino,
                                        transaccionDestino,
                                        definicion,
                                        columnasComunes,
                                        totalRegistrosTabla,
                                        Sub(filasCopiadas)
                                            Dim avanceTabla As Double = If(totalRegistrosTabla > 0,
                                                                           Math.Min(1.0, CDbl(filasCopiadas) / CDbl(totalRegistrosTabla)),
                                                                           1.0)
                                            ReportarProgreso(AlReportarProgreso, New ProgresoSincronizacion With {
                                                .IndiceTablaActual = indiceVisual,
                                                .TotalTablas = totalTablas,
                                                .NombreTablaActual = definicion.NombreAmigable,
                                                .MensajePrincipal = $"Sincronizando {definicion.NombreAmigable} ({indiceVisual}/{totalTablas})...",
                                                .Detalle = If(totalRegistrosTabla > 0,
                                                              $"{Math.Min(filasCopiadas, totalRegistrosTabla):N0} de {totalRegistrosTabla:N0} registros",
                                                              "Completado"),
                                                .RegistrosCopiadosTabla = filasCopiadas,
                                                .TotalRegistrosTabla = totalRegistrosTabla,
                                                .PorcentajeGlobal = Math.Min(0.98, basePorcentaje + (pesoTabla * avanceTabla))
                                            })
                                        End Sub,
                                        Cts).ConfigureAwait(False)

                                    If Not resCopia.Exitoso Then
                                        transaccionDestino.Rollback()
                                        Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo(
                                            If(String.IsNullOrWhiteSpace(resCopia.MensajeError),
                                               $"Error al copiar la tabla {definicion.NombreAmigable} hacia '{definicion.TipoBaseDestino}'.",
                                               resCopia.MensajeError))
                                    End If

                                    cronometroTabla.Stop()
                                    resumen.TablasSincronizadas.Add(New ResumenTablaSincronizada With {
                                        .Clave = definicion.Clave,
                                        .NombreAmigable = definicion.NombreAmigable,
                                        .RegistrosCopiados = resCopia.Datos,
                                        .DuracionMilisegundos = cronometroTabla.ElapsedMilliseconds
                                    })
                                    resumen.TotalRegistrosCopiados += resCopia.Datos
                                Next

                                ReportarProgreso(AlReportarProgreso, New ProgresoSincronizacion With {
                                    .IndiceTablaActual = totalTablas,
                                    .TotalTablas = totalTablas,
                                    .MensajePrincipal = "Confirmando cambios en la base de datos destino...",
                                    .Detalle = $"{resumen.TotalRegistrosCopiados:N0} registros sincronizados",
                                    .PorcentajeGlobal = 0.99
                                })

                                transaccionDestino.Commit()
                            Catch ex As OperationCanceledException
                                IntentarRollback(transaccionDestino)
                                Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo("La sincronización de la base de datos fue cancelada.")
                            Catch ex As SqlException
                                IntentarRollback(transaccionDestino)
                                Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo($"Error de SQL al sincronizar la base de datos: {ex.Message}")
                            Catch ex As Exception
                                IntentarRollback(transaccionDestino)
                                Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo($"Error inesperado al sincronizar la base de datos: {ex.Message}")
                            End Try
                        End Using
                    End Using
                Next

                cronometroTotal.Stop()
                resumen.DuracionTotalMilisegundos = cronometroTotal.ElapsedMilliseconds

                ReportarProgreso(AlReportarProgreso, New ProgresoSincronizacion With {
                    .IndiceTablaActual = totalTablas,
                    .TotalTablas = totalTablas,
                    .MensajePrincipal = "Base de datos local lista",
                    .Detalle = $"{resumen.TotalRegistrosCopiados:N0} registros actualizados",
                    .PorcentajeGlobal = 1.0
                })

                Return ResultadoSql(Of ResumenSincronizacionLocal).Exito(resumen)
            Catch ex As OperationCanceledException
                Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo("La sincronización de la base de datos fue cancelada.")
            Catch ex As SqlException
                Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo($"No se pudo conectar con SQL Server: {ex.Message}")
            Catch ex As Exception
                Return ResultadoSql(Of ResumenSincronizacionLocal).Fallo($"No se pudo completar la sincronización: {ex.Message}")
            Finally
                For Each par In conexionesOrigen
                    Try
                        par.Value.Dispose()
                    Catch
                    End Try
                Next
                conexionesOrigen.Clear()
            End Try
        End Function

        Private Shared Function ResolverDefiniciones(TablasCatalogo As IReadOnlyList(Of DefinicionTablaSincronizacion),
                                                     Opciones As OpcionesSincronizacion) As List(Of DefinicionTablaSincronizacion)
            Dim filtroClaves As HashSet(Of String) = Nothing
            If Opciones IsNot Nothing AndAlso Opciones.ClavesTablasFiltradas IsNot Nothing AndAlso Opciones.ClavesTablasFiltradas.Count > 0 Then
                filtroClaves = New HashSet(Of String)(
                    Opciones.ClavesTablasFiltradas.Where(Function(c) Not String.IsNullOrWhiteSpace(c)).Select(Function(c) c.Trim()),
                    StringComparer.OrdinalIgnoreCase)
            End If

            Dim resultado As New List(Of DefinicionTablaSincronizacion)()

            For Each item In TablasCatalogo
                If filtroClaves IsNot Nothing AndAlso Not filtroClaves.Contains(item.Clave.Trim()) Then
                    Continue For
                End If

                Dim tipoOrigen As TipoBaseDatos = If(Opciones?.TipoBaseOrigenOverride.HasValue, Opciones.TipoBaseOrigenOverride.Value, item.TipoBaseOrigen)
                Dim tipoDestino As TipoBaseDatos = If(Opciones?.TipoBaseDestinoOverride.HasValue, Opciones.TipoBaseDestinoOverride.Value, item.TipoBaseDestino)
                Dim tablaOrigen As String = AplicarBaseDatosATabla(item.TablaOrigen, Opciones?.BaseDatosOrigenOverride)
                Dim tablaDestino As String = AplicarBaseDatosATabla(item.TablaDestino, Opciones?.BaseDatosDestinoOverride)

                resultado.Add(New DefinicionTablaSincronizacion With {
                    .Clave = item.Clave,
                    .NombreAmigable = item.NombreAmigable,
                    .TipoBaseOrigen = tipoOrigen,
                    .TipoBaseDestino = tipoDestino,
                    .TablaOrigen = tablaOrigen,
                    .TablaDestino = tablaDestino,
                    .FiltroWhere = item.FiltroWhere,
                    .ColumnasIncluidas = New List(Of String)(item.ColumnasIncluidas),
                    .ColumnasExcluidas = New List(Of String)(item.ColumnasExcluidas),
                    .MantenerIdentity = item.MantenerIdentity,
                    .UsarTruncate = item.UsarTruncate,
                    .TamanoLote = item.TamanoLote,
                    .TimeoutSegundos = item.TimeoutSegundos,
                    .Orden = item.Orden,
                    .Activa = item.Activa
                })
            Next

            Return resultado
        End Function

        Private Shared Function AplicarBaseDatosATabla(NombreTabla As String, NuevaBaseDatos As String) As String
            If String.IsNullOrWhiteSpace(NuevaBaseDatos) Then
                Return NombreTabla
            End If

            Dim baseLimpia As String = NuevaBaseDatos.Trim().Trim("["c, "]"c)
            Dim segmentos = NombreTabla.
                Split("."c).
                Select(Function(s) s.Trim().Trim("["c, "]"c)).
                Where(Function(s) Not String.IsNullOrWhiteSpace(s)).
                ToArray()

            Select Case segmentos.Length
                Case 1
                    Return $"[{baseLimpia}].[dbo].[{segmentos(0)}]"
                Case 2
                    Return $"[{baseLimpia}].[{segmentos(0)}].[{segmentos(1)}]"
                Case 3
                    Return $"[{baseLimpia}].[{segmentos(1)}].[{segmentos(2)}]"
                Case Else
                    Return NombreTabla
            End Select
        End Function

        Private Shared Function EsMismaTablaYBase(ConnOrigen As SqlConnection,
                                                  ConnDestino As SqlConnection,
                                                  Definicion As DefinicionTablaSincronizacion) As Boolean
            If Not String.Equals(ConnOrigen.DataSource, ConnDestino.DataSource, StringComparison.OrdinalIgnoreCase) Then
                Return False
            End If

            Dim baseOrigen As String = ExtraerBaseDatosEfectiva(Definicion.TablaOrigen, ConnOrigen.Database)
            Dim baseDestino As String = ExtraerBaseDatosEfectiva(Definicion.TablaDestino, ConnDestino.Database)

            If Not String.Equals(baseOrigen, baseDestino, StringComparison.OrdinalIgnoreCase) Then
                Return False
            End If

            Dim tablaOrigen As String = ExtraerEsquemaYTabla(Definicion.TablaOrigen)
            Dim tablaDestino As String = ExtraerEsquemaYTabla(Definicion.TablaDestino)

            Return String.Equals(tablaOrigen, tablaDestino, StringComparison.OrdinalIgnoreCase)
        End Function

        Private Shared Function ExtraerBaseDatosEfectiva(NombreTabla As String, BasePorDefecto As String) As String
            Dim segmentos = NombreTabla.
                Split("."c).
                Select(Function(s) s.Trim().Trim("["c, "]"c)).
                Where(Function(s) Not String.IsNullOrWhiteSpace(s)).
                ToArray()

            If segmentos.Length = 3 Then
                Return segmentos(0)
            End If

            Return If(BasePorDefecto, String.Empty).Trim()
        End Function

        Private Shared Function ExtraerEsquemaYTabla(NombreTabla As String) As String
            Dim segmentos = NombreTabla.
                Split("."c).
                Select(Function(s) s.Trim().Trim("["c, "]"c)).
                Where(Function(s) Not String.IsNullOrWhiteSpace(s)).
                ToArray()

            Select Case segmentos.Length
                Case 1
                    Return $"dbo.{segmentos(0)}"
                Case 2
                    Return $"{segmentos(0)}.{segmentos(1)}"
                Case 3
                    Return $"{segmentos(1)}.{segmentos(2)}"
                Case Else
                    Return NombreTabla
            End Select
        End Function

        Private Async Function ObtenerOAbrirConexionOrigenAsync(Conexiones As Dictionary(Of TipoBaseDatos, SqlConnection),
                                                                TipoOrigen As TipoBaseDatos,
                                                                Cts As CancellationToken) As Task(Of SqlConnection)
            Dim existente As SqlConnection = Nothing
            If Conexiones.TryGetValue(TipoOrigen, existente) Then
                Return existente
            End If

            Dim nueva As SqlConnection = _fabricaConexion.CrearConexion(TipoOrigen)
            Await nueva.OpenAsync(Cts).ConfigureAwait(False)
            Conexiones(TipoOrigen) = nueva
            Return nueva
        End Function

        Private Shared Function ResolverColumnasComunes(ColsOrigen As List(Of ColumnaTablaDb),
                                                        ColsLocal As List(Of ColumnaTablaDb),
                                                        Definicion As DefinicionTablaSincronizacion) As List(Of String)
            Dim mapaLocal As New Dictionary(Of String, ColumnaTablaDb)(StringComparer.OrdinalIgnoreCase)
            For Each colLocal In ColsLocal
                If Not mapaLocal.ContainsKey(colLocal.NombreColumna) Then
                    mapaLocal(colLocal.NombreColumna) = colLocal
                End If
            Next

            Dim incluidas As HashSet(Of String) = Nothing
            If Definicion.ColumnasIncluidas IsNot Nothing AndAlso Definicion.ColumnasIncluidas.Count > 0 Then
                incluidas = New HashSet(Of String)(Definicion.ColumnasIncluidas.Select(Function(c) c.Trim()), StringComparer.OrdinalIgnoreCase)
            End If

            Dim excluidas As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            If Definicion.ColumnasExcluidas IsNot Nothing Then
                For Each colExcluida In Definicion.ColumnasExcluidas
                    If Not String.IsNullOrWhiteSpace(colExcluida) Then
                        excluidas.Add(colExcluida.Trim())
                    End If
                Next
            End If

            Dim resultado As New List(Of String)()

            For Each colOrigen In ColsOrigen
                Dim colLocal As ColumnaTablaDb = Nothing
                If Not mapaLocal.TryGetValue(colOrigen.NombreColumna, colLocal) Then
                    Continue For
                End If

                If colLocal.EsIdentity AndAlso Not Definicion.MantenerIdentity Then
                    Continue For
                End If

                If incluidas IsNot Nothing AndAlso Not incluidas.Contains(colOrigen.NombreColumna) Then
                    Continue For
                End If

                If excluidas.Contains(colOrigen.NombreColumna) Then
                    Continue For
                End If

                resultado.Add(colLocal.NombreColumna)
            Next

            Return resultado
        End Function

        Private Shared Sub IntentarRollback(Transaccion As SqlTransaction)
            Try
                If Transaccion IsNot Nothing AndAlso Transaccion.Connection IsNot Nothing Then
                    Transaccion.Rollback()
                End If
            Catch
            End Try
        End Sub

        Private Shared Sub ReportarProgreso(Callback As Action(Of ProgresoSincronizacion), Progreso As ProgresoSincronizacion)
            If Callback Is Nothing OrElse Progreso Is Nothing Then
                Return
            End If
            Callback.Invoke(Progreso)
        End Sub

    End Class

End Namespace