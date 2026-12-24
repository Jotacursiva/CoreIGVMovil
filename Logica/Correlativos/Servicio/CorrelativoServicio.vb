Imports System.Threading
Imports CoreIGVMovil.CorrelativoModels

Namespace Core

    Public Class CorrelativoServicio
        Inherits ServicioBase
        Implements ICorrelativoServicio

        Private ReadOnly _consultaSql As ICorrelativoConsultaSql

        Public Sub New(FabricaConexion As IFabricaConexion, ConsultaSql As ICorrelativoConsultaSql)
            MyBase.New(FabricaConexion)
            _consultaSql = ConsultaSql
        End Sub

        Public Async Function ServicioPrevisualizarSiguienteAsync(Solicitud As SolicitudCorrelativo,
                                                                  Cts As CancellationToken) As Task(Of ResultadoSql(Of CorrelativoGenerado)) Implements ICorrelativoServicio.ServicioPrevisualizarSiguienteAsync
            If Solicitud Is Nothing OrElse String.IsNullOrWhiteSpace(Solicitud.ClaveTipo) Then
                Return ResultadoSql(Of CorrelativoGenerado).Fallo("Debe especificar el tipo de correlativo.")
            End If

            Return Await ComenzarProcesoConsulta(
                TipoBaseDatos.Principal,
                Async Function(Conexion)
                    Return Await _consultaSql.ConsultaPrevisualizarSiguienteAsync(Conexion, Nothing, Solicitud, Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioListarContadoresAsync(ClaveTipoFiltro As String,
                                                            Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of ContadorCorrelativoDb))) Implements ICorrelativoServicio.ServicioListarContadoresAsync
            Return Await ComenzarProcesoConsulta(
                TipoBaseDatos.Principal,
                Async Function(Conexion)
                    Return Await _consultaSql.ConsultaListarContadoresAsync(Conexion, Nothing, ClaveTipoFiltro, Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function

        Public Async Function ServicioAjustarContadorAsync(Datos As DatosAjusteCorrelativo,
                                                           Cts As CancellationToken) As Task(Of ResultadoSql) Implements ICorrelativoServicio.ServicioAjustarContadorAsync
            If Datos Is Nothing Then
                Return ResultadoSql.Fallo("Los datos de ajuste de correlativo son obligatorios.")
            End If

            Return Await ComenzarProcesoTransaccion(
                TipoBaseDatos.Principal,
                Async Function(Conexion, Transaccion)
                    Return Await _consultaSql.ConsultaAjustarContadorAsync(Conexion, Transaccion, Datos, Cts).ConfigureAwait(False)
                End Function,
                Cts).ConfigureAwait(False)
        End Function

    End Class

End Namespace