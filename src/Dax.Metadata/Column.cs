using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using System.Diagnostics;

namespace Dax.Metadata
{
    [DebuggerDisplay("{Table.TableName.Name,nq}[{ColumnName.Name,nq}]")]
    public class Column
    {
        public Column(Table table) : this()
        {
            this.Table = table;
        }
        private Column()
        {
            ColumnHierarchies = new List<ColumnHierarchy>();
            ColumnSegments = new List<ColumnSegment>();
            GroupByColumns = new List<DaxName>();
        }

        [JsonIgnore]
        public Table Table { get; set; }
        public DaxName ColumnName { get; set; }
        public long ColumnCardinality { get; set; }
        public string DataType { get; set; }
        public string ColumnType { get; set; }
        public bool IsHidden { get; set; }
        public string Encoding { get; set; }
        public DaxExpression ColumnExpression { get; set; }
        public DaxNote DisplayFolder { get; set; }
        public string FormatString { get; set; }
        public DaxNote Description { get; set; }
        
        public string EncodingHint { get; set; }
        public bool IsAvailableInMDX { get; set; }
        public bool IsKey { get; set; }
        public bool IsNullable { get; set; }
        public bool IsUnique { get; set; }
        public bool? IsNameInferred { get; set; }
        public bool KeepUniqueRows { get; set; }
        public DaxName SourceColumn { get; set; }
        public DaxName SortByColumnName { get; set; }
        public List<DaxName> GroupByColumns { get; set; }
        public string State { get; set; }
        public bool IsRowNumber { get; set; }
        public bool IsCalculationGroupAttribute { get; set; }
        public bool IsReferenced { get; set; }

        public long DictionarySize { get; set; }

        /// <summary>
        /// Size in bytes of the string index of the column (STRING_INDEX_SIZE in DISCOVER_STORAGE_TABLE_COLUMNS).
        /// </summary>
        /// <remarks>
        /// Null when the value was not extracted: the compatibility level of the model is older than 1707,
        /// or the vpax file was created by an earlier version of this library.
        /// </remarks>
        public long? StringIndexSize { get; set; }

        /// <summary>
        /// Size in bytes of the full-text index of the column (FULLTEXT_INDEX_SIZE in DISCOVER_STORAGE_TABLE_COLUMNS).
        /// </summary>
        /// <remarks>
        /// Null when the value was not extracted: the compatibility level of the model is older than 1708,
        /// or the vpax file was created by an earlier version of this library.
        /// </remarks>
        public long? FullTextIndexSize { get; set; }

        // TODO - move to DaxName or similar class if we want to serialize this property
        [JsonIgnore]
        public string Dmv1100ColumnId { get; private set; }

        [JsonIgnore]
        public int Dmv1200ColumnId { get; private set; }

        public void SetDmv1100ColumnId( string dmv1100Id )
        {
            Dmv1100ColumnId = dmv1100Id;
            var openIdBracket = dmv1100Id.LastIndexOf('(');
            var closeIdBracket = dmv1100Id.LastIndexOf(')');
            if (openIdBracket >= 0 && closeIdBracket >= 0) {
                var stringDmv1200Id = dmv1100Id.Substring(openIdBracket + 1, closeIdBracket - (openIdBracket + 1));
                if (int.TryParse(stringDmv1200Id, out int intDmv1200Id)) {
                    Dmv1200ColumnId = intDmv1200Id;
                }
            }
        }

        public long DataSize {
            get {
                return ColumnSegments.Select(s => s.UsedSize).Sum();
            }
        }

        public long HierarchiesSize {
            get {
                return ColumnHierarchies.Select(h => h.UsedSize).Sum();
            }
        }

        /// <summary>
        /// Sum of data, dictionary, hierarchies, string index and full-text index sizes.
        /// A null StringIndexSize or FullTextIndexSize counts as 0.
        /// </summary>
        public long TotalSize {
            get {
                return DataSize + DictionarySize + HierarchiesSize + (StringIndexSize ?? 0) + (FullTextIndexSize ?? 0);
            }
        }
        /// <summary>
        /// Distinct values per row: ColumnCardinality divided by the rows of the table.
        /// Null when the table has no rows, or when the cardinality is 0, which means that it was not read
        /// (as for the RowNumber columns): a column with rows has at least one distinct value.
        /// </summary>
        public double? Selectivity {
            get {
                var tableRowsCount = this.Table?.RowsCount ?? 0;
                var columnCardinality = this.ColumnCardinality;
                return (columnCardinality > 0 && tableRowsCount > 0) 
                        ? ((double)columnCardinality) / ((double)tableRowsCount) 
                        : (double?)null;
            }
        }
        public List<ColumnHierarchy> ColumnHierarchies { get; }
        public List<ColumnSegment> ColumnSegments { get; }

        /// <summary>
        /// Restore references to Table object 
        /// Despite the request, Newtonsoft JSON.Net does not restore the table of the column
        /// </summary>
        /// <param name="context"></param>
        [OnDeserialized]
        internal void OnDeserializedMethod(StreamingContext context)
        {
            foreach (var ch in ColumnHierarchies) {
                ch.Column = this;
            }
            foreach (var cs in ColumnSegments) {
                cs.Column = this;
            }
        }

        [JsonIgnore]
        public bool IsResident => ColumnSegments.Any(s => s.IsResident??true);  // if IsResident is null this is an import model
    }
}
