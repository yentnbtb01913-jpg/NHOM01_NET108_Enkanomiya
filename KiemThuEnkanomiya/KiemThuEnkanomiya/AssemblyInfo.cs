using NUnit.Framework;

// Các CLASS test chạy song song với nhau; các ca trong cùng một class chạy lần lượt.
// Mỗi ca có driver riêng (field instance trong BaseTest), không dùng chung trạng thái static.
[assembly: Parallelizable(ParallelScope.Fixtures)]

// Tối đa 3 luồng: web Enkanomiya chạy trên chính máy này nên không mở quá nhiều Chrome cùng lúc.
[assembly: LevelOfParallelism(3)]
