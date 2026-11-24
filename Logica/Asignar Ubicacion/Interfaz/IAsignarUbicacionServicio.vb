Imports System.Threading
Imports CoreIGVMovil.AsignarUbicacionModels
Imports CoreIGVMovil.Core

Public Interface IAsignarUbicacionServicio
    Function ServicioBuscarDeposito(Datos As DatosBuscarDeposito, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarDeposito))
    Function ServicioBuscarCodigo(Datos As DatosBuscarCodigo, cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo))
    Function ServicioBuscarUbicacionCodigo(Datos As DatosConsultarUbicacion, cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoConsultarUbicacion))
    Function ServicioInsertarUbicacion(Datos As DatosGuardarUbicacionInventario,
                                       Cts As CancellationToken) As Task(Of ResultadoSql)
End Interface
