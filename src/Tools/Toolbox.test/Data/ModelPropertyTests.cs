//using Toolbox.Data;
//using Toolbox.Tools;

//namespace Toolbox.test.Data;

//public class ModelPropertyTests
//{
//    [Fact]
//    public void HeaderProperties_OnlyHeaderNumSet_OrderedByHeaderNum()
//    {
//        var headers = ModelPropertyTool.GetHeaderProperties<TestModel>();

//        headers.Select(x => x.Name).SequenceEqual(["Email", "FirstName", "LastName"]).BeTrue();
//        headers[1].Title.Be("First Name");
//    }

//    [Fact]
//    public void Sections_SplitByIdentityAndEditor()
//    {
//        ModelPropertyTool.GetIdentityProperties<TestModel>().Select(x => x.Name).SequenceEqual(["Email"]).BeTrue();
//        ModelPropertyTool.GetDetailProperties<TestModel>().Select(x => x.Name).SequenceEqual(["LastName", "FirstName", "Phone"]).BeTrue();
//        ModelPropertyTool.GetDisplayOnlyProperties<TestModel>().Select(x => x.Name).SequenceEqual(["CreatedUtc"]).BeTrue();
//    }

//    [Fact]
//    public void GetHeader_ReturnsValueOrNull()
//    {
//        var model = new TestModel { Email = "a@b.com", FirstName = "First", LastName = "Last" };

//        model.GetHeader(0).Be("a@b.com");
//        model.GetHeader(2).Be("Last");
//        model.GetHeader(5).BeNull();
//    }

//    private record TestModel : IPrimaryKey
//    {
//        public long? PrimaryKey => 1;

//        [Model(IsIdentity = true, Editor = ModelEditor.Email, IsRequired = true, HeaderNum = 0)]
//        public string Email { get; set; } = null!;

//        [Model(Editor = ModelEditor.Text, HeaderNum = 2)]
//        public string? LastName { get; set; }

//        [Model(Editor = ModelEditor.Text, HeaderNum = 1)]
//        public string? FirstName { get; set; }

//        [Model(Editor = ModelEditor.Phone)]
//        public string? Phone { get; set; }

//        [Model(Editor = ModelEditor.DisplayOnly)]
//        public DateTime CreatedUtc { get; set; }

//        [Model(Editor = ModelEditor.None)]
//        public string? Hidden { get; set; }

//        public string? NotModel { get; set; }
//    }
//}
