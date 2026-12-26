using LmsLinq;
using LmsLinq.Data;
using LmsLinq.Models;
using static System.Collections.Specialized.BitVector32;

// Pure C# (.NET 10) in-memory LMS — practice LINQ against real-shaped data.
var db = LmsDb.CreateSeeded(seed: 42);

 
// Q5

var studentLectures = db.EnrollmentList
                        .Where(enrollment =>
                         enrollment.Student.StudentNumber == "S202500108" &&
        enrollment.EnrollmentStatusId == 1 &&
        enrollment.Section.Term.TermCode == "2026-SPRING")
                        .Join(db.SectionMeetingSlotList, enroll => enroll.SectionId, slot => slot.SectionId,
                        (enroll, slot) => new
                        {
                            enroll,
                            slot
                        }).OrderBy(item => item.slot.DayCode)
                        .ThenBy(item => item.slot.StartTime)
                        .Select(sectionItem => new
                        {
                            sectionItem.slot.DayCode,
                            sectionItem.slot.StartTime,
                            sectionItem.enroll.Section.Course.Code,
                            sectionItem.enroll.Section.Course.Title,
                            sectionItem.enroll.Section.Term.TermCode,
                            location = $"@ {sectionItem.enroll.Section.Location}"
                        });




//Q6


//var teacherLecutes = db.SectionList
//                        .Join(db.SectionInstructorList , section=>section.Id, instructor => instructor.SectionId,(section,instructor)=> new
//                        {
//                             section,instructor
//                        }).Join(db.EnrollmentList,section=>section.section.Id)
//                        .Where(section => section.instructor.Instructor.EmployeeNumber== "EMP-2015-1000"
//                          && section.section.Term.TermCode == "2026-SPRIN"
//                          )
//                        .OrderBy(section => section.section.Id)
//                        .Select(instuctorData => new
//                        {
//                            instuctorData.section.Capacity,
//                            instuctorData.section.SectionCode,
//                            instuctorData.instructor.Instructor
//                        });





//Q1 
var today = new DateTime(2026, 3, 15);
var cutoffDate = today.AddDays(-30);
//query syntax
var students =
    from student in db.StudentList
    join user in db.UserList
      on student.UserId equals user.Id
    where student.AdmissionDate.Year == 2025
         && (
             user.LastLoginAtUtc == null ||
             user.LastLoginAtUtc <= cutoffDate
         )
    orderby user.LastLoginAtUtc.HasValue,
            user.LastLoginAtUtc
    select new
    {
        student.StudentNumber,
        FullName = string.Concat(user.FirstName, " ", user.LastName),
        LastLogin = user.LastLoginAtUtc == null
            ? "Never"
            : user.LastLoginAtUtc.ToString()
    };

// method synstax 

var querySyntax = db.StudentList
                .Join(db.UserList, student => student.Id, user => user.Id, (student, user) => new { student, user })
                .Where(studentUser => studentUser.student.AdmissionDate.Year == 2025 && (studentUser.user.LastLoginAtUtc == null || studentUser.user.LastLoginAtUtc <= cutoffDate))
                .OrderBy(studentUser => studentUser.user.LastLoginAtUtc.HasValue)
                .ThenBy(studentUser => studentUser.user.LastLoginAtUtc)
                .Select(studentUser => new
                {
                    studentUser.student.StudentNumber,

                    FullName = string.Concat(studentUser.user.FirstName, " ", studentUser.user.LastName),
                    LastLogin = studentUser.user.LastLoginAtUtc == null ? "Never" : studentUser.user.LastLoginAtUtc.Value.ToString("yyyy-MM-dd")

                });

//foreach (var student in querySyntax)
//    Console.WriteLine(student);




//=================================Q2  

/**
 Show the lesson plan of the first module of CS101 in order, with the minutes of each lesson
and the total time of the module.”
 */
var lessonPlan = from lesson in db.LessonList
                 join module in db.CourseModuleList
                 on lesson.ModuleId equals module.Id
                 join course in db.CourseList
                 on module.CourseId equals course.Id
                 where course.Code == "CS101" && module.Id == (from module in db.CourseModuleList
                                                               where module.CourseId == course.Id
                                                               orderby module.SortOrder
                                                               select module.Id).First()

                 orderby module.SortOrder ascending
                 select new
                 {
                     course.Code,
                     module.Title,

                     TotalAmount = (from lesson in db.LessonList where lesson?.ModuleId == module.Id select (int)lesson.EstimatedMinutes).Sum()
                 };

var lessonPlan2 = db.LessonList
                    .Join(db.CourseModuleList, lesson => lesson.ModuleId, module => module.Id, (lesson, module) => new { lesson, module })
                    .Join(db.CourseList, module => module.module.CourseId, course => course.Id, (module, course) => new { module, course })
                     .Where(x =>
                            x.course.Code == "CS101" &&
                            x.module.module.Id == db.CourseModuleList
                                .Where(m => m.CourseId == x.course.Id)
                                .OrderBy(m => m.SortOrder)
                                .Select(m => m.Id)
                                .First()
                        )
                    .OrderBy(lessonItem => lessonItem.module.module.SortOrder)
                    .Select(lessonItem => new
                    {
                        lessonItem.course.Code,
                        lessonItem.module.module.Title,
                        TotalAmount = db.LessonList.Where(lesson => lesson.ModuleId == lessonItem.module.module.Id).Select(lesson => (int)lesson.EstimatedMinutes).Sum()
                    });




//foreach (var item in lessonPlan)
//{
//    Console.WriteLine(item);
//}


/*
===================================Q3
*/

var termWithoutEnrollment = db.SectionList

                                .Join(
                                    db.AcademicTermList,
                                    sectionItem => sectionItem.TermId,
                                    term => term.Id,
                                    (sectionItem, term) => new
                                    {
                                        sectionItem,
                                        term
                                    }
                                )

                                .Where(sectionitem => sectionitem.term.TermCode == "2026-SPRING" && !db.EnrollmentList.Any(enroll => enroll.SectionId == sectionitem.sectionItem.Id && enroll.EnrollmentStatus.Code == "ENROLLED"))
                                .OrderBy(section => section.sectionItem.Id)
                                .Select(section => new
                                {
                                    section.sectionItem.SectionCode,
                                    section.sectionItem.Course.Title,
                                    section.sectionItem.Capacity
                                });

//foreach (var item in termWithoutEnrollment)
//    Console.WriteLine(item);





/***
 * 
 * Q4 
 * 
 */

var instuctorDB = db.InstructorList
        .Where(instructor => instructor.Department.Code == "SE")
           .Join(db.UserList, instructor => instructor.UserId, user => user.Id, (instructor, user) => new { instructor, user })
         .Select(instructor => new InstructorAward(instructor.instructor.HireDate, string.Concat(instructor.user.FirstName, " ", instructor.user.LastName), instructor.instructor.AcademicTitle))
         .OrderBy(instructor => instructor.HireDate).Take(5);



//Q5 

var weekTimeTable = db.StudentList.Where(student => student.StudentNumber == "S202500108")
                       .Join(db.EnrollmentList, student => student.Id, enroll => enroll.StudentId,
                          (student, enroll) => new
                          {
                              student,
                              enroll
                          }
                       ).Where(enrolled => enrolled.enroll.Section.Term.TermCode == "2026-SPRING" && enrolled.enroll.EnrollmentStatus.Code == "ENROLLED")
                       .SelectMany(enrollData => enrollData.enroll.Section.MeetingSlots, (enroll, slot) => new
                       {
                           slot.DayCode,
                           slot.StartTime,
                           slot.Section.Course.Title,
                           slot.Section.Location
                       }
                      ).OrderBy(ernolled => ernolled.DayCode).ThenBy(enrolled => enrolled.StartTime).ToList();

//foreach (var item in weekTimeTable)
//{
//    Console.WriteLine(item);
//}
//Q6


var instructorList = db.SectionList
                .Where(section => section.Term.TermCode == "2026-SPRING")
                 .Where(section => section.Instructors.Any(assignment =>
                      assignment.Instructor.EmployeeNumber == "EMP-2015-1000"))
                 .Select(section => new
                 {
                     section.SectionCode,
                     section.Capacity,
                     enrolled = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED"),
                     wishlist = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Code == "WISHLIST"),
                     fill = section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED") * 100.0 / section.Capacity
                 }).OrderByDescending(section => section.SectionCode);

//foreach (var item in instructorList)
//{
//    Console.WriteLine(item);
//}


//Q7 

var invoicesList = db.PaymentList
                    .GroupBy(payment => new { payment.PaymentMethod.Id, payment.PaymentMethod.Name })
                    .Select(item => new
                    {
                        MethodName = item.Key.Name,
                        TotalAmount = item.Sum(p => p.Amount),
                        largest = item.Max(p => p.Amount)
                    }).OrderByDescending(item => item.TotalAmount).ToList();

//foreach (var item in invoicesList)
//{
//    Console.WriteLine(item);
//}
//Q8

var instructorListSection = db.SectionList
                .Where(section => section.Term.TermCode == "2026-SPRING")
                .SelectMany(section => section.Instructors);

var instructorList2 = db.InstructorList
                .Where(instructor => !instructorListSection
                .Any(instructor1 => instructor1.Id == instructor.Id))
                .Select(instructor => new
                {
                    instructor.Department.Code,
                    FullName = string.Concat(instructor.User.FirstName, " ", instructor.User.LastName),
                    instructor.AcademicTitle
                }).OrderBy(instructor => instructor.AcademicTitle).ToList();

//Console.WriteLine(instructorList2.Count);




/// <summary>
/// Q9
/// </summary>
/// <param name="HireDate"></param>
/// <param name="FullName"></param>
/// <param name="Title"></param>
/// 
var courseLists = db.CourseList.Where(data => data.Title.Contains("data", StringComparison.OrdinalIgnoreCase)).ToList();
var progrmaList = db.ProgramList.Where(program => program.Name.Contains("data", StringComparison.OrdinalIgnoreCase)).ToList();

var departmentList = db.DepartmentList.Where(dept => dept.Name.Contains("data", StringComparison.OrdinalIgnoreCase)).ToList();
// Combine all three as a common type, then filter for only Customer objects
var filteredResults = courseLists.Cast<object>()
    .Concat(progrmaList.Cast<object>())
    .Concat(departmentList.Cast<object>()).ToList();
//.OfType<Course>();


//foreach (var item in filteredResults.OfType<Course>())
//{
//    Console.WriteLine(item);
//}


//tasak 10 

var freeSection = db.SectionList.Where(section => section.Term.TermCode == "2026-SPRING" && section.Enrollments.Count(enrollment => enrollment.EnrollmentStatus.Code == "ENROLLED") < section.Capacity)
                    .Select(section => new
                    {
                        section.SectionCode,
                        nextStusent = section.Enrollments.Where(enrollment => enrollment.EnrollmentStatus.Code == "WAITLIST").OrderBy(enrollment => enrollment).FirstOrDefault(),

                    }).Where(result => result.nextStusent != null);
//Console.WriteLine(freeSection);


//Q11 

var sectionStudents = db.SectionList
                        .Where(section => section.SectionCode == "CS101-T6-S1" &&
                        section.Enrollments.Any(
                            enroll => enroll.EnrollmentStatus.Code == "ENROLLED"
                            )
                        )
                        .SelectMany(section =>
                            section.Enrollments.Select(enroll => new
                            {
                                enroll.Student.User.FirstName,
                                enroll.Student.User.LastName
                            }).OrderBy(enroll => enroll.LastName).ThenBy(enroll => enroll.FirstName).Skip(10).Take(10)
                        );

//foreach (var item in sectionStudents)
//{
//    Console.WriteLine(item);
//}
//taks 12 

var invoiceData = db.InvoiceList.Where(invoice => invoice.InvoiceNumber == "INV-2026-SPRING-S202100014")
                    .Select(invoice => new
                    {
                        invoice.Items,
                        remingin = invoice.TotalAmount - invoice.PaidAmount,
                    }).ToList();

//foreach (var item in invoiceData)
//{
//    foreach (var item1 in item.Items)
//        {
//        Console.WriteLine($"item:{ item1}");
//        }
//    Console.WriteLine($"Remaining: {item.remingin}");
//}
// Q13 

var invoices = db.InvoiceList.Where(invoice => invoice.PaidAmount < invoice.TotalAmount)
        .OrderBy(invoice => invoice.InvoiceNumber)
        .Select((invoice, index) => new
        {
            BatchIndex = index / 100,
            invoice.InvoiceNumber,
            invoice.Items,
            Email = invoice.Student.User.Email
        }).GroupBy(invoice => invoice.BatchIndex).Select(batch => new
        {
            batch.Key,
            firstEmail = batch.First().Email,
            LastEmail = batch.Last().Email
        });

//foreach (var item in invoices)
//{
//    Console.WriteLine(item);
//}
//Console.WriteLine(invoices);


//Q14  i can't solve it 


//var coursesPassed = db.StudentList.Where(student => student.StudentNumber == "S202400059")
//                .Join(db.ProgramMembershipList, student => student.Id, program => program.StudentId, (student, program) => new
//                {
//                    student,
//                    program
//                }).Join(db.ProgramCourseList, course => course.program.ProgramId, program => program.Id, (course, program) => new
//                {
//                    course,
//                    program
//                })
//    .Where(courseData =>  courseData.course.program. == courseData.course.id !db.EnrollmentList
//    .Any(enroll => enroll.StudentId == courseData.course.student.Id &&

//      enroll.FinalScore >= enroll.Section.Course.PassingScore
//    ));


    //Q15 

    var studentList = db.StudentList.Where(student => student.CurrentGpa < 2.0m)
                        .Join(db.EnrollmentList, student => student.Id, enroll => enroll.StudentId, (student, enroll) => new
                        {
                            enroll.EnrollmentStatus.Code,
                            enroll.Section.Term.TermCode,
                            enroll.AttendanceRecords,
                            enroll.Id,
                            enroll,
                            student
                        }).Where(enrollData => enrollData.Code == "ENROLLED" && enrollData.TermCode == "2026-SPRING")
                        .Join(db.AttendanceRecordList, enroll => enroll.Id, attend => attend.EnrollmentId, (enroll, attend) => new
                        {
                            attend,
                            enroll
                        }).Where(attend => attend.attend.AttendanceStatus.Code == "ABSENT")
                        .Select(data => new
                        {
                            data.enroll.student.StudentNumber,
                            data.enroll.student.CurrentGpa,
                            data.enroll.enroll.Section.SectionCode
                        }).OrderBy(data => data.CurrentGpa).ToList();

//Console.WriteLine(studentList.Count);

//foreach (var item in studentList)
//{
//    Console.WriteLine(item);
//}


//Q16 

var prefectStudents = db.EnrollmentList.Where(enroll => enroll.Section.Term.TermCode == "2025-SPRING")
                        .Select(enroll => new
                        {
                            enroll.Student.StudentNumber,
                            enroll.Section.Course.Code,
                            countRecord = enroll.AttendanceRecords.Count(),
                            countSessiion = enroll.Section.AttendanceSessions.Count(),
                            countMinutes = enroll.AttendanceRecords.Any(m => m.MinutesLate > 0),
                            absernce = enroll.AttendanceRecords.All(attend => attend.AttendanceStatus.CountsAsPresent)
                        }).Where(enroll => enroll.countRecord == enroll.countSessiion && !enroll.countMinutes && enroll.absernce)
                           .OrderBy(enroll => enroll.StudentNumber).ToList();
//foreach (var item in prefectStudents)
//{
//    Console.WriteLine($"{item.StudentNumber} - {item.Code} - seesion {item.countSessiion}");
//}

//Q17 

var studentListOfficer = db.StudentList.Where(student => student.CurrentGpa < 2.0m)
                    .Join(db.EnrollmentList, student => student.Id, enroll => enroll.StudentId, (student, enroll) => new
                    {

                        enroll,
                        student
                    }).Where(enrollData => enrollData.enroll.EnrollmentStatus.Code == "ENROLLED")
                    .Join(db.InvoiceList, student => student.student.Id, invoice => invoice.StudentId, (student, invoice) => new
                    {
                        student,
                        invoice
                    }).GroupBy(invoice => invoice.invoice.StudentId)

                    .Select(data => new
                    {
                        studentNumber = data.First().invoice.Student.StudentNumber,
                        CurrentGPA = data.First().invoice.Student.CurrentGpa,
                        Owes = data.Sum(invoice => invoice.invoice.TotalAmount - invoice.invoice.PaidAmount)
                    }).Where(data => data.Owes > 0).OrderBy(data => data.CurrentGPA).ThenByDescending(data => data.Owes).ToList();

//foreach (var item in studentListOfficer)
//{
//    Console.WriteLine(item);
//}


//Q18  

var hardestCourse = db.EnrollmentList.Where(ernoll => ernoll.Section.Term.TermCode == "2025-SPRING")
                        .GroupBy(enroll => enroll.Section.Course)
                        .Select(enrollData => new hardestCourse
                        (
                             enrollData.Key.Code,
                           enrollData.Average(course => course.FinalScore),
                            enrollData.Min(course => course.FinalScore),
                            enrollData.Max(course => course.FinalScore)
                        )).OrderBy(enrollData => enrollData.avergeCourse).Take(5);

//foreach (var item in hardestCourse)
//{
//    Console.WriteLine(item);
//}

//Q19 

var lastTerm = db.EnrollmentList.Where(ernoll => ernoll.Student.StudentNumber == "S202300178" && ernoll.FinalGrade != null)
    .Select(enroll => enroll.Section.Term).Distinct()
    .OrderBy(term => term.StartDate)
     .FirstOrDefault();
var studentHistory = db.EnrollmentList.Where(ernoll => ernoll.Student.StudentNumber == "S202300178" && ernoll.FinalGrade != null)

       .Select(enrollData => new studentHistory(
                            enrollData.Section.Term.StartDate,
                             enrollData.Section.Course.Code,
                            enrollData.FinalGrade,
                            enrollData.FinalScore >= enrollData.Section.Course.PassingScore ? enrollData.Section.Course.CreditHours : 0
                            )).OrderBy(history => history.lastTerm)
                            .ThenBy(history => history.courseCode);

//foreach (var item in studentHistory)
//{
//    Console.WriteLine(item);   
//}

//Q20 

var extraSection = db.EnrollmentList.Where(ernoll => ernoll.Section.Term.TermCode == "2026-SPRING" && ernoll.EnrollmentStatus.Code == "ENROLLED")

                        .GroupBy(section => section.SectionId)
                        .Select(enroll => new
                        {

                            enroll.First().Section.Capacity,
                            sectionSpace = (double)enroll.Count() / enroll.First().Section.Capacity * 100
                        }).OrderBy(ernoll => ernoll.sectionSpace).Where(enroll => enroll.sectionSpace >= 80.0);

//foreach (var item in extraSection)
//{
//    Console.WriteLine(item);
//}



public record studentHonor
(
    string studentNumber,
    string courseCode,
    int sesstionNumber
);

public record studentHistory(
      DateOnly lastTerm,
      string courseCode,
      string? finalGrade,
      decimal? creditHours
    );
public record hardestCourse(
string courseCoe,
decimal? avergeCourse,
decimal? minFinalScore,
decimal? maxFinalScore
);
public record InstructorAward(
DateOnly HireDate,
string FullName,
string? Title
);
















  