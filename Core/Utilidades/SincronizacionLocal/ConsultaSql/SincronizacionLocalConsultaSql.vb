Imports System.Data
Imports System.Linq
Imports System.Text.RegularExpressions
Imports System.Threading
Imports CoreIGVMovil.Core
Imports CoreIGVMovil.SincronizacionLocalModels
Imports Dapper
Imports Microsoft.Data.SqlClient

Namespace Logica

    Public Class SincronizacionLocalConsultaSql
        Inherits ConsultaSqlBase
        Implements ISincronizacionLocalConsultaSql

        Private Shared ReadOnly PatronIdentificador As New Regex("^[A-Za-z0-9_@#\$ ]+$", RegexOptions.Compiled)

        Public Function ObtenerColumnasTablaAsync(Conn As SqlConnection,
                                                  Transaccion As SqlTransaction,
                                                  NombreTabla As String,
                                                  Cts As CancellationToken) As Task(Of ResultadoSql(Of List(Of ColumnaTablaDb))) Implements ISincronizacionLocalConsultaSql.ObtenerColumnasTablaAsync
            Return EjecutarConsultaAsync(Of List(Of ColumnaTablaDb))(Async Function()
                                                                         Dim partes = DescomponerNombreTabla(NombreTabla)
                                                                         Dim prefijoBase As String = If(String.IsNullOrWhiteSpace(partes.BaseDatos),
                                                                                                        String.Empty,
                                                                                                        $"[{partes.BaseDatos}].")

                                                                         Dim consulta As String = $"SELECT
                                                                             c.name AS NombreColumna,
                                                                             c.is_identity AS EsIdentity
                                                                         FROM {prefijoBase}sys.columns AS c WITH (NOLOCK)
                                                                         INNER JOIN {prefijoBase}sys.tables AS t WITH (NOLOCK)
                                                                             ON t.object_id = c.object_id
                                                                         INNER JOIN {prefijoBase}sys.schemas AS s WITH (NOLOCK)
                                                                             ON s.schema_id = t.schema_id
                                                                         WHERE s.name = @Esquema
                                                                           AND t.name = @Tabla
                                                                           AND c.is_computed = 0
                                                                           AND c.system_type_id <> 189
                                                                         ORDER BY c.column_id ASC;"

                                                                         Dim parametros As New DynamicParameters()
                                                                         parametros.Add("@Esquema", partes.Esquema, DbType.String, size:=128)
                                                                         parametros.Add("@Tabla", partes.Tabla, DbType.String, size:=128)

                                                                         Dim comando As New CommandDefinition(
                                                                             consulta,
                                                                             parametros,
                                                                             Transaccion,
                                                                             commandTimeout:=60,
                                                                             commandType:=CommandType.Text,
                                                                             cancellationToken:=Cts)

                                                                         Dim columnas = (Await Conn.QueryAsync(Of ColumnaTablaDb)(comando).ConfigureAwait(False)).ToList()
                                                                         Return ResultadoSql(Of List(Of ColumnaTablaDb)).Exito(columnas)
                                                                     End Function)
        End Function

        Public Function ContarRegistrosOrigenAsync(ConnOrigen As SqlConnection,
                                                   Definicion As DefinicionTablaSincronizacion,
                                                   Cts As CancellationToken) As Task(Of ResultadoSql(Of Long)) Implements ISincronizacionLocalConsultaSql.ContarRegistrosOrigenAsync
            Return EjecutarConsultaAsync(Of Long)(Async Function()
                                                      Dim tablaOrigenSegura As String = FormatearNombreTablaSeguro(Definicion.TablaOrigen)
                                                      Dim clausulaWhere As String = If(String.IsNullOrWhiteSpace(Definicion.FiltroWhere),
                                                                                       String.Empty,
                                                                                       $" WHERE {Definicion.FiltroWhere.Trim()}")

                                                      Dim consulta As String = $"SELECT COUNT_BIG(1) FROM {tablaOrigenSegura} WITH (NOLOCK){clausulaWhere};"
                                                      Dim comando As New CommandDefinition(
                                                          consulta,
                                                          commandTimeout:=Definicion.TimeoutSegundos,
                                                          commandType:=CommandType.Text,
                                                          cancellationToken:=Cts)

                                                      Dim total As Long = Await ConnOrigen.ExecuteScalarAsync(Of Long)(comando).ConfigureAwait(False)
                                                      Return ResultadoSql(Of Long).Exito(total)
                                                  End Function)
        End Function

        Public Function CopiarTablaEnLoteAsync(ConnOrigen As SqlConnection,
                                               ConnLocal As SqlConnection,
                                               TransaccionLocal As SqlTransaction,
                                               Definicion As DefinicionTablaSincronizacion,
                                               ColumnasComunes As IReadOnlyList(Of String),
                                               TotalRegistrosOrigen As Long,
                                               AlReportarFilas As Action(Of Long),
                                               Cts As CancellationToken) As Task(Of ResultadoSql(Of Long)) Implements ISincronizacionLocalConsultaSql.CopiarTablaEnLoteAsync
            Return EjecutarConsultaAsync(Of Long)(Async Function()
                                                      If ColumnasComunes Is Nothing OrElse ColumnasComunes.Count = 0 Then
                                                          Return ResultadoSql(Of Long).Fallo($"No existen columnas compatibles para sincronizar la tabla {Definicion.NombreAmigable}.")
                                                      End If

                                                      Dim tablaOrigenSegura As String = FormatearNombreTablaSeguro(Definicion.TablaOrigen)
                                                      Dim tablaDestinoSegura As String = FormatearNombreTablaSeguro(Definicion.TablaDestino)
                                                      Dim listaColumnasSql As String = String.Join(", ", ColumnasComunes.Select(Function(c) FormatearIdentificadorSeguro(c)))
                                                      Dim clausulaWhere As String = If(String.IsNullOrWhiteSpace(Definicion.FiltroWhere),
                                                                                       String.Empty,
                                                                                       $" WHERE {Definicion.FiltroWhere.Trim()}")

                                                      Dim sqlLimpieza As String = If(Definicion.UsarTruncate,
                                                                                     $"TRUNCATE TABLE {tablaDestinoSegura};",
                                                                                     $"DELETE FROM {tablaDestinoSegura};")

                                                      Using cmdLimpiar As New SqlCommand(sqlLimpieza, ConnLocal, TransaccionLocal)
                                                          cmdLimpiar.CommandTimeout = Definicion.TimeoutSegundos
                                                          Await cmdLimpiar.ExecuteNonQueryAsync(Cts).ConfigureAwait(False)
                                                      End Using

                                                      If TotalRegistrosOrigen <= 0 Then
                                                          AlReportarFilas?.Invoke(0)
                                                          Return ResultadoSql(Of Long).Exito(0)
                                                      End If

                                                      Dim sqlSelectOrigen As String = $"SELECT {listaColumnasSql} FROM {tablaOrigenSegura} WITH (NOLOCK){clausulaWhere};"
                                                      Dim opcionesBulk As SqlBulkCopyOptions = SqlBulkCopyOptions.TableLock
                                                      If Definicion.MantenerIdentity Then
                                                          opcionesBulk = opcionesBulk Or SqlBulkCopyOptions.KeepIdentity
                                                      End If

                                                      Dim ultimoConteoReportado As Long = 0

                                                      Using cmdOrigen As New SqlCommand(sqlSelectOrigen, ConnOrigen)
                                                          cmdOrigen.CommandTimeout = Definicion.TimeoutSegundos

                                                          Using lector As SqlDataReader = Await cmdOrigen.ExecuteReaderAsync(CommandBehavior.Default, Cts).ConfigureAwait(False)
                                                              Using lectorCompatible As New LectorBulkCompatible(lector)
                                                                  Using bulkCopy As New SqlBulkCopy(ConnLocal, opcionesBulk, TransaccionLocal)
                                                                      bulkCopy.DestinationTableName = tablaDestinoSegura
                                                                      bulkCopy.BatchSize = Math.Max(500, Definicion.TamanoLote)
                                                                      bulkCopy.BulkCopyTimeout = Math.Max(60, Definicion.TimeoutSegundos)
                                                                      bulkCopy.EnableStreaming = True
                                                                      bulkCopy.NotifyAfter = Math.Max(250, bulkCopy.BatchSize \ 2)

                                                                      For Each columna In ColumnasComunes
                                                                          bulkCopy.ColumnMappings.Add(columna, columna)
                                                                      Next

                                                                      Dim manejadorProgreso As SqlRowsCopiedEventHandler = Sub(sender, args)
                                                                                                                               ultimoConteoReportado = args.RowsCopied
                                                                                                                               AlReportarFilas?.Invoke(args.RowsCopied)
                                                                                                                           End Sub

                                                                      AddHandler bulkCopy.SqlRowsCopied, manejadorProgreso
                                                                      Try
                                                                          Await bulkCopy.WriteToServerAsync(lectorCompatible, Cts).ConfigureAwait(False)
                                                                      Finally
                                                                          RemoveHandler bulkCopy.SqlRowsCopied, manejadorProgreso
                                                                      End Try
                                                                  End Using
                                                              End Using
                                                          End Using
                                                      End Using

                                                      Dim totalFinal As Long = Math.Max(ultimoConteoReportado, TotalRegistrosOrigen)
                                                      AlReportarFilas?.Invoke(totalFinal)
                                                      Return ResultadoSql(Of Long).Exito(totalFinal)
                                                  End Function)
        End Function
        Private Shared Function DescomponerNombreTabla(NombreTabla As String) As (BaseDatos As String, Esquema As String, Tabla As String)
            If String.IsNullOrWhiteSpace(NombreTabla) Then
                Throw New ArgumentException("El nombre de la tabla no puede estar vacío.")
            End If

            Dim segmentos = NombreTabla.
                Split("."c).
                Select(Function(s) s.Trim().Trim("["c, "]"c)).
                Where(Function(s) Not String.IsNullOrWhiteSpace(s)).
                ToArray()

            Select Case segmentos.Length
                Case 1
                    ValidarIdentificador(segmentos(0))
                    Return (String.Empty, "dbo", segmentos(0))
                Case 2
                    ValidarIdentificador(segmentos(0))
                    ValidarIdentificador(segmentos(1))
                    Return (String.Empty, segmentos(0), segmentos(1))
                Case 3
                    ValidarIdentificador(segmentos(0))
                    ValidarIdentificador(segmentos(1))
                    ValidarIdentificador(segmentos(2))
                    Return (segmentos(0), segmentos(1), segmentos(2))
                Case Else
                    Throw New ArgumentException($"El formato de la tabla '{NombreTabla}' no es válido.")
            End Select
        End Function

        Private Shared Function FormatearNombreTablaSeguro(NombreTabla As String) As String
            Dim partes = DescomponerNombreTabla(NombreTabla)
            If String.IsNullOrWhiteSpace(partes.BaseDatos) Then
                Return $"[{partes.Esquema}].[{partes.Tabla}]"
            End If
            Return $"[{partes.BaseDatos}].[{partes.Esquema}].[{partes.Tabla}]"
        End Function

        Private Shared Function FormatearIdentificadorSeguro(Identificador As String) As String
            Dim limpio As String = If(Identificador, String.Empty).Trim().Trim("["c, "]"c)
            ValidarIdentificador(limpio)
            Return $"[{limpio}]"
        End Function

        Private Shared Sub ValidarIdentificador(Identificador As String)
            If String.IsNullOrWhiteSpace(Identificador) OrElse Not PatronIdentificador.IsMatch(Identificador) Then
                Throw New ArgumentException($"El identificador SQL '{Identificador}' contiene caracteres no permitidos.")
            End If
        End Sub
        Private NotInheritable Class LectorBulkCompatible
            Implements IDataReader

            Private ReadOnly _lector As IDataReader

            Public Sub New(lector As IDataReader)
                _lector = lector
            End Sub

            Public ReadOnly Property Depth As Integer Implements IDataReader.Depth
                Get
                    Return _lector.Depth
                End Get
            End Property

            Public ReadOnly Property IsClosed As Boolean Implements IDataReader.IsClosed
                Get
                    Return _lector.IsClosed
                End Get
            End Property

            Public ReadOnly Property RecordsAffected As Integer Implements IDataReader.RecordsAffected
                Get
                    Return _lector.RecordsAffected
                End Get
            End Property

            Public ReadOnly Property FieldCount As Integer Implements IDataRecord.FieldCount
                Get
                    Return _lector.FieldCount
                End Get
            End Property

            Default Public ReadOnly Property Item(i As Integer) As Object Implements IDataRecord.Item
                Get
                    Return _lector(i)
                End Get
            End Property

            Default Public ReadOnly Property Item(name As String) As Object Implements IDataRecord.Item
                Get
                    Return _lector(name)
                End Get
            End Property

            Public Sub Close() Implements IDataReader.Close
                _lector.Close()
            End Sub

            Public Sub Dispose() Implements IDisposable.Dispose
                _lector.Dispose()
            End Sub

            Public Function GetBoolean(i As Integer) As Boolean Implements IDataRecord.GetBoolean
                Return _lector.GetBoolean(i)
            End Function

            Public Function GetByte(i As Integer) As Byte Implements IDataRecord.GetByte
                Return _lector.GetByte(i)
            End Function

            Public Function GetBytes(i As Integer, fieldOffset As Long, buffer() As Byte, bufferoffset As Integer, length As Integer) As Long Implements IDataRecord.GetBytes
                Return _lector.GetBytes(i, fieldOffset, buffer, bufferoffset, length)
            End Function

            Public Function GetChar(i As Integer) As Char Implements IDataRecord.GetChar
                Return _lector.GetChar(i)
            End Function

            Public Function GetChars(i As Integer, fieldoffset As Long, buffer() As Char, bufferoffset As Integer, length As Integer) As Long Implements IDataRecord.GetChars
                Return _lector.GetChars(i, fieldoffset, buffer, bufferoffset, length)
            End Function

            Public Function GetData(i As Integer) As IDataReader Implements IDataRecord.GetData
                Return _lector.GetData(i)
            End Function

            Public Function GetDataTypeName(i As Integer) As String Implements IDataRecord.GetDataTypeName
                Return _lector.GetDataTypeName(i)
            End Function

            Public Function GetDateTime(i As Integer) As Date Implements IDataRecord.GetDateTime
                Return _lector.GetDateTime(i)
            End Function

            Public Function GetDecimal(i As Integer) As Decimal Implements IDataRecord.GetDecimal
                Return _lector.GetDecimal(i)
            End Function

            Public Function GetDouble(i As Integer) As Double Implements IDataRecord.GetDouble
                Return _lector.GetDouble(i)
            End Function

            Public Function GetFieldType(i As Integer) As Type Implements IDataRecord.GetFieldType
                Return _lector.GetFieldType(i)
            End Function

            Public Function GetFloat(i As Integer) As Single Implements IDataRecord.GetFloat
                Return _lector.GetFloat(i)
            End Function

            Public Function GetGuid(i As Integer) As Guid Implements IDataRecord.GetGuid
                Return _lector.GetGuid(i)
            End Function

            Public Function GetInt16(i As Integer) As Short Implements IDataRecord.GetInt16
                Return _lector.GetInt16(i)
            End Function

            Public Function GetInt32(i As Integer) As Integer Implements IDataRecord.GetInt32
                Return _lector.GetInt32(i)
            End Function

            Public Function GetInt64(i As Integer) As Long Implements IDataRecord.GetInt64
                Return _lector.GetInt64(i)
            End Function

            Public Function GetName(i As Integer) As String Implements IDataRecord.GetName
                Return _lector.GetName(i)
            End Function

            Public Function GetOrdinal(name As String) As Integer Implements IDataRecord.GetOrdinal
                Return _lector.GetOrdinal(name)
            End Function

            Public Function GetSchemaTable() As DataTable Implements IDataReader.GetSchemaTable
                Return _lector.GetSchemaTable()
            End Function

            Public Function GetString(i As Integer) As String Implements IDataRecord.GetString
                Return _lector.GetString(i)
            End Function

            Public Function GetValue(i As Integer) As Object Implements IDataRecord.GetValue
                Return _lector.GetValue(i)
            End Function

            Public Function GetValues(values() As Object) As Integer Implements IDataRecord.GetValues
                Return _lector.GetValues(values)
            End Function

            Public Function IsDBNull(i As Integer) As Boolean Implements IDataRecord.IsDBNull
                Return _lector.IsDBNull(i)
            End Function

            Public Function NextResult() As Boolean Implements IDataReader.NextResult
                Return _lector.NextResult()
            End Function

            Public Function Read() As Boolean Implements IDataReader.Read
                Return _lector.Read()
            End Function

        End Class

    End Class

End Namespace