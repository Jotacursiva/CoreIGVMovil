Imports System.Threading
Imports CoreIGVMovil.RecepcionCanastoModels.RecepcionCanastoModels
Namespace Core
    Public Class RecepcionCanastoServicio
        Inherits ServicioBase
        Implements IRecepcionCanastoServicio

        Private ReadOnly _consultaSql As IRecepcionCanastoConsultaSql

        Public Sub New(FabricaConexion As IFabricaConexion,
                       ConsultaSql As IRecepcionCanastoConsultaSql)
            MyBase.New(FabricaConexion)
            _consultaSql = ConsultaSql

        End Sub

        Public Function ServicioConsultaSqlCodigo(Datos As DatosBuscarCodigo, Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo)) Implements IRecepcionCanastoServicio.ServicioConsultaSqlCodigo
            Return ComenzarProcesoConsulta(TipoBaseDatos.Canasto, Async Function(Conexion)
                                                                      Return Await _consultaSql.ConsultaBuscarCodigoSistema(Conexion, Datos, Cts)
                                                                  End Function,
                                           Cts)
        End Function




    End Class





End Namespace


