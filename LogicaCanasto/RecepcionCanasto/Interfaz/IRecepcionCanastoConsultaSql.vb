Imports System.Threading
Imports CoreIGVMovil.Core
Imports Microsoft.Data.SqlClient
Imports CoreIGVMovil.RecepcionCanastoModels.RecepcionCanastoModels

Public Interface IRecepcionCanastoConsultaSql
    Function ConsultaBuscarCodigoSistema(Conn As SqlConnection,
                                                          Datos As DatosBuscarCodigo,
                                                          Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo))
End Interface
