Imports System.Threading
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.RecepcionCanastoModels.RecepcionCanastoModels
Public Interface IRecepcionCanastoServicio
    Function ServicioConsultaSqlCodigo(Datos As DatosBuscarCodigo, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo))
End Interface
