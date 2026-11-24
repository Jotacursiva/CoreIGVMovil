

Imports System.Data
Imports System.Threading
Imports CoreIGVMovil.RecepcionCanastoModels.RecepcionCanastoModels
Imports Dapper
Imports Microsoft.Data.SqlClient

Namespace Core

    Public Class RecepcionCanastoConsultaSql
        Inherits ConsultaSqlBase
        Implements IRecepcionCanastoConsultaSql



        ''' <summary>
        ''' 
        ''' </summary>
        ''' <param name="Conn"></param>
        ''' <param name="Datos"></param>
        ''' <param name="Cts"></param>
        ''' <returns></returns>
        Public Function ConsultaBuscarCodigoSistema(Conn As SqlConnection,
                                                          Datos As DatosBuscarCodigo,
                                                          Cts As CancellationToken) As Task(Of ResultadoSql(Of ResultadoBuscarCodigo)) Implements IRecepcionCanastoConsultaSql.ConsultaBuscarCodigoSistema
            Return EjecutarConsultaAsync(Of ResultadoBuscarCodigo)(Async Function()
                                                                       Dim Consulta As String = "  select Top 1 P.c_Codigo AS Codigo, P.c_Descri as Producto, P.c_Marca as Marca, P.c_Modelo as Modelo
  from dbo.MA_PRODUCTOS as P
  left join ma_codigos as D
  on P.c_Codigo = D.c_codnasa
  Where D.c_codigo = @Codigo"
                                                                       Dim Comando = New CommandDefinition(Consulta, Datos, Nothing, commandType:=CommandType.Text, cancellationToken:=Cts)
                                                                       Dim Resultado = Await Conn.QueryFirstOrDefaultAsync(Of ResultadoBuscarCodigo)(Comando).ConfigureAwait(False)
                                                                       If Resultado Is Nothing Then
                                                                           Return ResultadoSql(Of ResultadoBuscarCodigo).Fallo("No se encontro el producto en la base de datos")
                                                                       End If
                                                                       Return ResultadoSql(Of ResultadoBuscarCodigo).Exito(Resultado)
                                                                   End Function)
        End Function

    End Class






End Namespace

