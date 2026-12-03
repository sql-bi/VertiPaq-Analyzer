namespace Dax.Metadata.Tests
{
    using System.IO;
    using System.Linq;
    using Dax.ViewModel;
    using Dax.Vpax.Tools;
    using Xunit;

    public class ColumnIndexSizeTests
    {
        private static Model GetModel(long? stringIndexSize, long? fullTextIndexSize)
        {
            var model = new Model();
            var table = new Table(model) { TableName = new DaxName("Sales") };
            model.Tables.Add(table);
            table.Columns.Add(new Column(table) { ColumnName = new DaxName("Name"), DictionarySize = 100, StringIndexSize = stringIndexSize, FullTextIndexSize = fullTextIndexSize });
            table.Columns.Add(new Column(table) { ColumnName = new DaxName("Quantity"), DictionarySize = 100 });
            return model;
        }

        private static Model RoundTrip(Model model)
        {
            using var stream = new MemoryStream();
            VpaxTools.ExportVpax(stream, model);
            stream.Position = 0;
            return VpaxTools.ImportVpax(stream, importDatabase: false).DaxModel;
        }

        [Fact]
        public void IndexSizes_ZeroSurvivesRoundTripTest()
        {
            var column = RoundTrip(GetModel(0, 0)).Tables.Single().Columns.Single(c => c.ColumnName.Name == "Name");

            Assert.Equal(0, column.StringIndexSize);
            Assert.Equal(0, column.FullTextIndexSize);
        }

        [Fact]
        public void IndexSizes_NullSurvivesRoundTripTest()
        {
            var column = RoundTrip(GetModel(null, null)).Tables.Single().Columns.Single(c => c.ColumnName.Name == "Name");

            Assert.Null(column.StringIndexSize);
            Assert.Null(column.FullTextIndexSize);
        }

        [Fact]
        public void IndexSizes_ValuesSurviveRoundTripTest()
        {
            var column = RoundTrip(GetModel(30, 70)).Tables.Single().Columns.Single(c => c.ColumnName.Name == "Name");

            Assert.Equal(30, column.StringIndexSize);
            Assert.Equal(70, column.FullTextIndexSize);
        }

        [Fact]
        public void IndexSizes_IncludedInTotalSizeTest()
        {
            var table = GetModel(30, 70).Tables.Single();
            var name = table.Columns.Single(c => c.ColumnName.Name == "Name");
            var quantity = table.Columns.Single(c => c.ColumnName.Name == "Quantity");

            Assert.Equal(200, name.TotalSize);
            Assert.Equal(100, quantity.TotalSize);
            Assert.Equal(300, table.ColumnsTotalSize);
            Assert.Equal(300, table.TableSize);
            Assert.Equal(30, table.ColumnsStringIndexSize);
            Assert.Equal(70, table.ColumnsFullTextIndexSize);
        }

        [Fact]
        public void IndexSizes_TableSumIsNullOnlyWhenAllColumnsAreNullTest()
        {
            var tableWithNulls = GetModel(null, null).Tables.Single();
            Assert.Null(tableWithNulls.ColumnsStringIndexSize);
            Assert.Null(tableWithNulls.ColumnsFullTextIndexSize);

            // String index available (1707) but not full-text index
            var tableWithZero = GetModel(0, null).Tables.Single();
            Assert.Equal(0, tableWithZero.ColumnsStringIndexSize);
            Assert.Null(tableWithZero.ColumnsFullTextIndexSize);
        }

        [Fact]
        public void IndexSizes_ChangePercentagesTest()
        {
            var model = new VpaModel(GetModel(30, 70));
            var name = model.Columns.Single(c => c.ColumnName == "Name");
            var quantity = model.Columns.Single(c => c.ColumnName == "Quantity");

            Assert.Equal(30, name.StringIndexSize);
            Assert.Equal(70, name.FullTextIndexSize);
            Assert.Equal(200.0 / 300.0, name.PercentageTable, 10);
            Assert.Equal(100.0 / 300.0, quantity.PercentageDatabase, 10);
        }
    }
}
