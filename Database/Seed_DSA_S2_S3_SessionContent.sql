-- Seed the authored DSA-S2 and DSA-S3 session content from the local TrainingAssessmentPortal database.
-- Safe to rerun: matching rows are updated, missing rows are inserted, new descriptive questions are appended once, and unrelated existing rows are retained.
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'dbo.SessionNotes', N'U') IS NULL
    CREATE TABLE dbo.SessionNotes (SessionId NVARCHAR(30) NOT NULL PRIMARY KEY, ContentHtml NVARCHAR(MAX) NOT NULL, UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME());
IF OBJECT_ID(N'dbo.SessionQuizQuestions', N'U') IS NULL
    CREATE TABLE dbo.SessionQuizQuestions (SessionQuizQuestionId INT IDENTITY(1,1) NOT NULL PRIMARY KEY, SessionId NVARCHAR(30) NOT NULL, QuizType NVARCHAR(30) NOT NULL, DisplayOrder INT NOT NULL, QuestionLabel NVARCHAR(100) NOT NULL, QuestionText NVARCHAR(MAX) NOT NULL, OptionsJson NVARCHAR(MAX) NOT NULL, AnswerTimeSeconds INT NOT NULL, Marks INT NOT NULL, CorrectOptionIndex INT NULL, QuestionType NVARCHAR(30) NOT NULL DEFAULT 'Single Choice', CorrectOptionIndexesJson NVARCHAR(MAX) NOT NULL DEFAULT '[]', UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(), CONSTRAINT UQ_SessionQuizQuestions UNIQUE(SessionId, QuizType, DisplayOrder));
IF OBJECT_ID(N'dbo.SessionProgrammingExercises', N'U') IS NULL
    CREATE TABLE dbo.SessionProgrammingExercises (SessionProgrammingExerciseId INT IDENTITY(1,1) NOT NULL PRIMARY KEY, SessionId NVARCHAR(30) NOT NULL, ItemLabel NVARCHAR(100) NOT NULL, Question NVARCHAR(MAX) NOT NULL, StarterCode NVARCHAR(MAX) NOT NULL DEFAULT '', TestCasesJson NVARCHAR(MAX) NOT NULL, UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(), CONSTRAINT UQ_SessionProgrammingExercises UNIQUE(SessionId, ItemLabel));
IF OBJECT_ID(N'dbo.SessionDescriptiveAssignments', N'U') IS NULL
    CREATE TABLE dbo.SessionDescriptiveAssignments (SessionDescriptiveAssignmentId INT IDENTITY(1,1) NOT NULL PRIMARY KEY, SessionId NVARCHAR(30) NOT NULL, ItemLabel NVARCHAR(100) NOT NULL, QuestionsJson NVARCHAR(MAX) NOT NULL, UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(), CONSTRAINT UQ_SessionDescriptiveAssignments UNIQUE(SessionId, ItemLabel));

BEGIN TRANSACTION;
DECLARE @Notes TABLE (SessionId NVARCHAR(30), ContentHtml NVARCHAR(MAX));
INSERT INTO @Notes (SessionId, ContentHtml) VALUES
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'<h2>Class Relationships in Java: Association, Aggregation &amp; Inheritance</h2><h3>1. Association</h3><p>The general relationship where one class uses or knows about another. Objects have independent lifecycles and neither owns the other.</p><ul><li>Example: Teacher and Student, Customer and Order.</li><li>Can be one-to-one, one-to-many, many-to-one or many-to-many.</li><li>Aggregation and Composition are specialised forms of association.</li></ul><h3>2. Aggregation (Has-a relationship)</h3><p>Exists when a reference variable of one class is a member variable of another class.</p><ul><li>A whole-part relationship, but the part can exist independently of the whole (a weak &quot;has-a&quot;).</li><li>Example 1: Department has a manager, which is an Employee reference.</li><li>Example 2: Library has many Book objects.</li></ul><pre><code>class Employee {
String empName; int empId; String contact; String address;
}</code></pre><pre><code>class Department {
String deptName; int deptId;
Employee manager;        // reference of Employee -&gt; Has-a
}</code></pre><pre><code>class Library {
List&lt;Book&gt; books;        // Library has many Books
}</code></pre><p><strong>Remember:</strong> Aggregation = reference variable as a member. No extends is involved.</p><h3>3. Composition (a quick contrast)</h3><p>A strong form of aggregation where the part cannot exist without the whole. If the whole is destroyed, the parts are destroyed too. Example: House and Room.</p><table><thead><tr><th></th><th>Association</th><th>Aggregation</th><th>Composition</th></tr></thead><tbody><tr><td>Nature</td><td>Uses / knows</td><td>Has-a (weak)</td><td>Has-a (strong)</td></tr><tr><td>Lifecycle</td><td>Independent</td><td>Part independent</td><td>Part depends on whole</td></tr><tr><td>Example</td><td>Teacher–Student</td><td>Department–Employee</td><td>House–Room</td></tr></tbody></table><h3>4. Inheritance (Is-a relationship)</h3><p>A child class (subclass) acquires the properties and behaviours of a parent class (superclass), which gives code reusability.</p><pre><code>class Vehicle {
void start() { System.out.println(&quot;Vehicle starts&quot;); }
}</code></pre><pre><code>class Car extends Vehicle {      // Car is-a Vehicle
void music() { System.out.println(&quot;Playing music&quot;); }
}</code></pre><h4>Key points</h4><ul><li>Keyword: extends for classes, implements for interfaces.</li><li>Java does not support multiple inheritance with classes (avoids the diamond problem). Use interfaces instead.</li><li>super refers to the parent class; super() calls the parent constructor.</li><li>The parent constructor runs first, then the child constructor.</li><li>Private members are not directly accessible in the subclass.</li><li>Method overriding provides runtime polymorphism.</li><li>Every class implicitly extends Object.</li></ul><h3>Quick Rule</h3><ul><li>Is-a → Inheritance</li><li>Has-a → Aggregation or Composition</li><li>Uses → Association</li></ul>' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'<article style="font-family:Arial,sans-serif;color:#172554;line-height:1.55"><h1>Java Arrays: Session Notes</h1><p>These notes cover the concepts tested in the MCQ quizzes and the programming exercises (leap years, removing elements, duplicates, and similar array problems).</p><h2>1. Array Basics</h2><p>An array is a fixed-size collection of elements of the same type, stored in contiguous memory.</p><p>The size is set when the array is created and cannot change afterwards.</p><p>Indexing starts at 0. The last valid index is length - 1.</p><p>length is a property (no parentheses): arr.length, not arr.length().</p><h2>2. Declaration and Initialization</h2><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>int arr[] = new int[3];          // size 3, all elements default
int[] a = {1, 2, 3};             // declare and initialize together
int b[] = {5, 10, 15, 20};       // C-style brackets are also valid</code></pre><p>Invalid forms that appear in quizzes:</p><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>int a[3] = new int[3];   // size cannot go in the declaration
int a = new int[3];      // missing [] on the variable type
int[] a = new int(3);    // must use square brackets, not parentheses
int[] a = new int[];     // size is required when not using {}</code></pre><h2>3. Default Values</h2><p>When an array is created with new, every element gets a default value.</p><table style="border-collapse:collapse;width:100%"><tr><td style="border:1px solid #cbd5e1;padding:6px">Array type</td><td style="border:1px solid #cbd5e1;padding:6px">Default value</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">int, long, short, byte</td><td style="border:1px solid #cbd5e1;padding:6px">0</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">double, float</td><td style="border:1px solid #cbd5e1;padding:6px">0.0</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">boolean</td><td style="border:1px solid #cbd5e1;padding:6px">false</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">char</td><td style="border:1px solid #cbd5e1;padding:6px">&#39;\u0000&#39; (null character)</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">Objects (String, etc.)</td><td style="border:1px solid #cbd5e1;padding:6px">null</td></tr></table><h2>4. Accessing and Modifying Elements</h2><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>int arr[] = {2, 4, 6, 8};
System.out.println(arr[0]);        // 2
System.out.println(arr[arr[0] - 1]); // arr[1] = 4  (index can be an expression)
arr[2] = arr[0] + arr[1];          // assignment uses values from the array</code></pre><p>Tips for tracing code:</p><p>Work from the inside out for nested indexes. In arr[arr[2]], first find arr[2], then use that value as the index.</p><p>arr[0] + arr[1] + arr[2] adds values, not indexes.</p><p>Unassigned elements of an int array are 0, so they add nothing to a sum.</p><h2>5. ArrayIndexOutOfBoundsExcep' AS NVARCHAR(MAX)) + N'tion</h2><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>int[] arr = new int[5];       // valid indexes: 0 to 4
System.out.println(arr[5]);   // ArrayIndexOutOfBoundsException</code></pre><p>Any index below 0 or at or above length throws this runtime exception.</p><p>It is not a compile-time error, and it does not return 0 or null.</p><p>A common cause is a loop written as i &lt;= arr.length instead of i &lt; arr.length.</p><h2>6. Traversing an Array</h2><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>// Standard loop
for (int i = 0; i &lt; arr.length; i++) {
    System.out.println(arr[i]);
}

// Skip elements (every second element)
for (int i = 0; i &lt; arr.length; i += 2) { ... }

// Reverse order
for (int i = arr.length - 1; i &gt;= 0; i--) { ... }</code></pre><h2>7. Common Array Patterns</h2><p>Sum</p><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>int sum = 0;
for (int i = 0; i &lt; arr.length; i++) {
    sum += arr[i];
}</code></pre><p>Maximum (minimum is the same with &lt;)</p><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>int max = arr[0];
for (int i = 1; i &lt; arr.length; i++) {
    if (arr[i] &gt; max) max = arr[i];
}</code></pre><p>Count elements matching a condition</p><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>int count = 0;
for (int i = 0; i &lt; arr.length; i++) {
    if (arr[i] % 2 == 0) count++;
}</code></pre><p>Swap two elements</p><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>int temp = arr[0];
arr[0] = arr[3];
arr[3] = temp;</code></pre><p>Always use a temporary variable. Writing arr[0] = arr[3]; arr[3] = arr[0]; loses the original value.</p><h2>8. Returning a New Array (Core Exercise Pattern)</h2><p>Because arrays have a fixed size, you cannot delete an element in place. Every &quot;remove&quot; exercise follows the same two-pass approach:</p><p>Pass 1: count how many elements should be kept.</p><p>Create a new array of that size.</p><p>Pass 2: copy the kept elements into the new array using a separate index.</p><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>public static int[] removeElement(int[] arr, int element) {
    int count = 0;
    for (int i = 0; i &lt; arr.length; i++) {
        if (arr[i] != element) count++;
    }

    int[] result = new int[count];
    int index = 0;
    for (int i = 0; i &lt; arr.length; i++) {
        if (arr[i] != element) {
            result[index++] = arr[i];
        }
    }
    return result;
}</code></pre><p>The only part that changes between exercises is the condition inside the if.</p><p>Exercise</p><p>Keep an element when</p><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>Remove negative numbers</code></pre><p>arr[i] &gt;= 0</p><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>Remove a given number</code></pre><p>arr[i] != element</p><pre style="background:#f1f5f9;' + N'padding:10px;white-space:pre-wrap"><code>Remove zeros</code></pre><p>arr[i] != 0</p><p>Remove numbers divisible by d</p><p>arr[i] % d != 0</p><p>Remove numbers greater than a limit</p><p>arr[i] &lt;= limit</p><p>Keep only even numbers</p><p>arr[i] % 2 == 0</p><p>Remove largest or smallest</p><p>arr[i] != max or arr[i] != min (find max or min first)</p><h2>9. Duplicate-Related Exercises</h2><p>Remove consecutive duplicates</p><p>Keep an element if it is the first one, or if it differs from the previous element.</p><p>if (i == 0 || arr[i] != arr[i - 1]) { /* keep */ }</p><p>Remove all duplicates (keep first occurrence)</p><p>Keep arr[i] only if it has not appeared earlier in the array. Check indexes 0 to i - 1 with an inner loop.</p><p>Elements that appear exactly once, or more than once</p><p>For each element, count how many times it appears in the whole array with an inner loop. Keep it if the count is 1 (unique elements) or greater than 1 (repeated elements). For repeated elements, make sure each value is added only once to the result.</p><h2>10. Generating a Sequence into an Array</h2><p>Some exercises ask for the next N numbers that satisfy a rule (leap years, primes, multiples of 7). Use this pattern:</p><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>int[] result = new int[15];
int found = 0;
while (found &lt; 15) {
    if (/* year satisfies the rule */) {
        result[found++] = year;
    }
    year++;
}
return result;</code></pre><p>The array size is known in advance (the &quot;next N&quot;), so no counting pass is needed.</p><p>Use a while loop, because you do not know how many numbers must be checked before finding N matches.</p><p>Include the starting number by checking it before incrementing.</p><p>Leap year rule</p><p>(year % 4 == 0 &amp;&amp; year % 100 != 0) || (year % 400 == 0)</p><p>2000 is a leap year (divisible by 400). 1900 is not (divisible by 100 but not 400).</p><p>Prime check</p><p>A number is prime if it is greater than 1 and has no divisor from 2 up to its square root.</p><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>static boolean isPrime(int n) {
    if (n &lt; 2) return false;
    for (int i = 2; i * i &lt;= n; i++) {
        if (n % i == 0) return false;
    }
    return true;
}</code></pre><h2>11. Printing Results</h2><pre style="background:#f1f5f9;padding:10px;white-space:pre-wrap"><code>for (int i = 0; i &lt; result.length; i++) {
    System.out.println(result[i]);   // each value on its own line
}
System.out.print(result[i] + &quot; &quot;);   // values on one line separated by spaces</code></pre><p>println moves to a new line after printing. print does not.</p><h2>12. Common Mistakes to Avoid</h2><p>Using arr.length() instead of arr.length.</p><p>Looping with i &lt;= arr.length, which causes ArrayIndexOutOfBoundsException.</p><p>Trying to shrink an array in place instead of building a new one.</p><p>Forgetting the separate index (index++) when copying into the r' + N'esult array.</p><p>Returning null after implementing the logic, so the stub code is never replaced.</p><p>Starting the max or min at 0 instead of arr[0], which gives wrong answers for all-negative or all-positive arrays.</p><p>Mixing up the value and the index when tracing nested access like arr[arr[1]].</p><h2>13. Quick Revision Checklist</h2><p>Index starts at 0, last index is length - 1.</p><p>length has no parentheses.</p><p>Default values: 0 for numbers, false for boolean, null for objects.</p><p>Out-of-range access throws ArrayIndexOutOfBoundsException at runtime.</p><p>Array size is fixed, so removing elements means count, create, copy.</p><p>Swapping needs a temp variable.</p><p>Know the sum, max, min and count patterns by heart.</p><p>Be able to trace code step by step before choosing an answer.</p><h3>Keep condition by exercise</h3><table style="border-collapse:collapse;width:100%"><tr><td style="border:1px solid #cbd5e1;padding:6px">Exercise</td><td style="border:1px solid #cbd5e1;padding:6px">Keep an element when</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">Remove negative numbers</td><td style="border:1px solid #cbd5e1;padding:6px">arr[i] &gt;= 0</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">Remove a given number</td><td style="border:1px solid #cbd5e1;padding:6px">arr[i] != element</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">Remove zeros</td><td style="border:1px solid #cbd5e1;padding:6px">arr[i] != 0</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">Remove numbers divisible by d</td><td style="border:1px solid #cbd5e1;padding:6px">arr[i] % d != 0</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">Remove numbers greater than a limit</td><td style="border:1px solid #cbd5e1;padding:6px">arr[i] &lt;= limit</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">Keep only even numbers</td><td style="border:1px solid #cbd5e1;padding:6px">arr[i] % 2 == 0</td></tr><tr><td style="border:1px solid #cbd5e1;padding:6px">Remove largest or smallest</td><td style="border:1px solid #cbd5e1;padding:6px">arr[i] != max or arr[i] != min (find max or min first)</td></tr></table></article>');
MERGE dbo.SessionNotes AS target
USING @Notes AS source ON target.SessionId = source.SessionId
WHEN MATCHED THEN UPDATE SET ContentHtml = source.ContentHtml, UpdatedAt = SYSUTCDATETIME()
WHEN NOT MATCHED THEN INSERT (SessionId, ContentHtml, UpdatedAt) VALUES (source.SessionId, source.ContentHtml, SYSUTCDATETIME());

DECLARE @Quizzes TABLE (SessionId NVARCHAR(30), QuizType NVARCHAR(30), DisplayOrder INT, QuestionLabel NVARCHAR(100), QuestionText NVARCHAR(MAX), OptionsJson NVARCHAR(MAX), AnswerTimeSeconds INT, Marks INT, CorrectOptionIndex INT NULL, QuestionType NVARCHAR(30), CorrectOptionIndexesJson NVARCHAR(MAX));
INSERT INTO @Quizzes (SessionId, QuizType, DisplayOrder, QuestionLabel, QuestionText, OptionsJson, AnswerTimeSeconds, Marks, CorrectOptionIndex, QuestionType, CorrectOptionIndexesJson)
VALUES
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 1, CAST(N'Question-1' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Aggregation]
class Engine {
Engine() { System.out.println("Engine created"); }
}
public class Car {
Engine engine;
Car() {
engine = new Engine();
System.out.println("Car created");
}
public static void main(String[] args) {
new Car();
}
}' AS NVARCHAR(MAX)), CAST(N'["Car created, then Engine created","Engine created, then Car created","Car created","Compilation error"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 2, CAST(N'Question-2' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Aggregation]
class Address {
String city = "Pune";
}
class Student {
Address address;
}
public class Test {
public static void main(String[] args) {
Student s = new Student();
System.out.println(s.address.city);
}
}' AS NVARCHAR(MAX)), CAST(N'["Pune","null","Compilation error","NullPointerException at runtime"]' AS NVARCHAR(MAX)), 60, 1, 3, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 3, CAST(N'Question-3' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Inheritance]
class Parent {
Parent() { System.out.print("P "); }
}
class Child extends Parent {
Child() { System.out.print("C "); }
}
public class Test {
public static void main(String[] args) {
new Child();
new Child();
}
}' AS NVARCHAR(MAX)), CAST(N'["P C P C","C P C P","P P C C","C C"]' AS NVARCHAR(MAX)), 60, 1, 0, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 4, CAST(N'Question-4' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Inheritance]
class Animal {
Animal(String name) {
System.out.println("Animal");
}
}
class Dog extends Animal {
Dog() {
System.out.println("Dog");
}
}
public class Test {
public static void main(String[] args) {
new Dog();
}
}' AS NVARCHAR(MAX)), CAST(N'["Animal, then Dog","Dog","Compilation error, because the implicit super() finds no matching Animal() constructor","Runtime exception"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 5, CAST(N'Question-5' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Inheritance]
class A {
void show() { System.out.println("A"); }
}
class B extends A {
void show() { System.out.println("B"); }
}
public class Test {
public static void main(String[] args) {
A obj = new B();
obj.show();
}
}' AS NVARCHAR(MAX)), CAST(N'["A","B","AB","Compilation error"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 6, CAST(N'Question-6' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Inheritance]
class A {
int x = 10;
}
class B extends A {
int x = 20;
}
public class Test {
public static void main(String[] args) {
A obj = new B();
System.out.println(obj.x);
}
}' AS NVARCHAR(MAX)), CAST(N'["20","10","0","Compilation error"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 7, CAST(N'Question-7' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Aggregation]
class Room {
int no = 1;
}
class Building {
Room room;
Building(Room r) { room = r; }
}
public class Test {
public static void main(String[] args) {
Room r = new Room();
Building b1 = new Building(r);
Building b2 = new Building(r);
b1.room.no = 5;
System.out.println(b2.room.no);
}
}' AS NVARCHAR(MAX)), CAST(N'["1","0","5","Compilation error"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 8, CAST(N'Question-8' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Association]
class Student {
String name = "Ravi";
String getName() { return name; }
}
class Teacher {
void display(Student s) {
System.out.println("Teacher knows " + s.getName());
}
}
public class Test {
public static void main(String[] args) {
new Teacher().display(new Student());
}
}' AS NVARCHAR(MAX)), CAST(N'["Teacher knows null","Teacher knows name","Compilation error, because Teacher must extend Student","Teacher knows Ravi"]' AS NVARCHAR(MAX)), 60, 1, 3, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 9, CAST(N'Question-9' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Inheritance]
class A {
void print() { System.out.print("A"); }
}
class B extends A {
void print() {
super.print();
System.out.print("B");
}
}
public class Test {
public static void main(String[] args) {
new B().print();
}
}' AS NVARCHAR(MAX)), CAST(N'["B","BA","AB","Infinite recursion"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 10, CAST(N'Question-10' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Inheritance]
class A {
private int x = 5;
}
class B extends A {
void show() {
System.out.println(x);
}
}
public class Test {
public static void main(String[] args) {
new B().show();
}
}' AS NVARCHAR(MAX)), CAST(N'["5","0","Compilation error, because x has private access in A","NullPointerException"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 1, CAST(N'Question-1' AS NVARCHAR(MAX)), CAST(N'Which of the following relationships is best modelled using aggregation?   [Aggregation]' AS NVARCHAR(MAX)), CAST(N'["Student and Person","Customer and Address","Circle and Shape","Bike and Vehicle"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 2, CAST(N'Question-2' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Aggregation]
class Engine {
int hp = 100;
}
class Car {
Engine engine;
void setEngine(Engine e) { engine = e; }
}
public class Test {
public static void main(String[] args) {
Car c = new Car();
Engine e = new Engine();
c.setEngine(e);
e.hp = 150;
System.out.println(c.engine.hp);
}
}' AS NVARCHAR(MAX)), CAST(N'["100","150","0","Compilation error"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 3, CAST(N'Question-3' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Inheritance]
class Vehicle {
void start() { System.out.println("Vehicle started"); }
}
class Bike extends Vehicle {
void ride() { System.out.println("Riding"); }
}
public class Test {
public static void main(String[] args) {
Bike b = new Bike();
b.start();
b.ride();
}
}' AS NVARCHAR(MAX)), CAST(N'["Riding only","Compilation error, because start() is not defined in Bike","Vehicle started, then Riding","Riding, then Vehicle started"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 4, CAST(N'Question-4' AS NVARCHAR(MAX)), CAST(N'What will be the result of the below code?   [Inheritance]
class Vehicle {}
class Bike extends Vehicle {
void ride() { System.out.println("Riding"); }
}
public class Test {
public static void main(String[] args) {
Vehicle v = new Bike();
v.ride();
}
}' AS NVARCHAR(MAX)), CAST(N'["Riding","Nothing is printed","ClassCastException at runtime","Compilation error, because ride() is not found in Vehicle"]' AS NVARCHAR(MAX)), 60, 1, 3, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 5, CAST(N'Question-5' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Association]
class Doctor {
String name = "Meena";
Patient patient;
}
class Patient {
String name = "Arun";
Doctor doctor;
}
public class Test {
public static void main(String[] args) {
Doctor d = new Doctor();
Patient p = new Patient();
d.patient = p;
p.doctor = d;
System.out.println(d.patient.doctor.name);
}
}' AS NVARCHAR(MAX)), CAST(N'["Meena","Arun","NullPointerException","Compilation error"]' AS NVARCHAR(MAX)), 60, 1, 0, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 6, CAST(N'Question-6' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Inheritance]
class Account {
protected int balance = 500;
}
class Savings extends Account {
int getBalance() { return balance; }
}
public class Test {
public static void main(String[] args) {
System.out.println(new Savings().getBalance());
}
}' AS NVARCHAR(MAX)), CAST(N'["0","Compilation error, because balance is protected","NullPointerException","500"]' AS NVARCHAR(MAX)), 60, 1, 3, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 7, CAST(N'Question-7' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Inheritance]
class Person {
String name;
Person(String n) {
name = n;
System.out.println("Person " + n);
}
}
class Student extends Person {
Student(String n) {
super(n);
System.out.println("Student " + n);
}
}
public class Test {
public static void main(String[] args) {
new Student("Asha");
}
}' AS NVARCHAR(MAX)), CAST(N'["Student Asha, then Person Asha","Student Asha","Person Asha, then Student Asha","Compilation error"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 8, CAST(N'Question-8' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Inheritance]
class A {
void show(int x) { System.out.println("A int"); }
}
class B extends A {
void show(double x) { System.out.println("B double"); }
}
public class Test {
public static void main(String[] args) {
B obj = new B();
obj.show(5);
}
}' AS NVARCHAR(MAX)), CAST(N'["B double","A int","Compilation error","Both A int and B double"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 9, CAST(N'Question-9' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Inheritance]
class Shape {
double area() { return 0; }
}
class Circle extends Shape {
double area() { return 3; }
}
class Square extends Shape {
double area() { return 4; }
}
public class Test {
public static void main(String[] args) {
Shape[] arr = { new Circle(), new Square(), new Shape() };
double sum = 0;
for (Shape s : arr) sum += s.area();
System.out.println(sum);
}
}' AS NVARCHAR(MAX)), CAST(N'["0.0","7","7.0","Compilation error"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 10, CAST(N'Question-10' AS NVARCHAR(MAX)), CAST(N'What will be the output of the below code?   [Aggregation + Inheritance]
class Part {
Part() { System.out.print("Part "); }
}
class Whole {
Part p = new Part();
Whole() { System.out.print("Whole "); }
}
class SubWhole extends Whole {
SubWhole() { System.out.print("Sub "); }
}
public class Test {
public static void main(String[] args) {
new SubWhole();
}
}' AS NVARCHAR(MAX)), CAST(N'["Part Whole Sub","Whole Part Sub","Sub Whole Part","Part Sub Whole"]' AS NVARCHAR(MAX)), 60, 1, 0, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 1, CAST(N'Question-1' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {5, 10, 15, 20};
System.out.println(arr.length);' AS NVARCHAR(MAX)), CAST(N'["3","4","5","20"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 2, CAST(N'Question-2' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {2, 4, 6, 8};
System.out.println(arr[arr[0] - 1]);' AS NVARCHAR(MAX)), CAST(N'["2","4","6","8"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 3, CAST(N'Question-3' AS NVARCHAR(MAX)), CAST(N'What is the index of the first element in a Java array?' AS NVARCHAR(MAX)), CAST(N'["0","1","-1","Depends on the array size"]' AS NVARCHAR(MAX)), 60, 1, 0, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 4, CAST(N'Question-4' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {4, 6, 8};
arr[2] = arr[0] + arr[1];
System.out.println(arr[2]);' AS NVARCHAR(MAX)), CAST(N'["8","10","12","Error"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 5, CAST(N'Question-5' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = new int[3];
arr[0] = 5;
arr[1] = arr[0] + 2;
System.out.println(arr[0] + arr[1] + arr[2]);' AS NVARCHAR(MAX)), CAST(N'["5","7","12","Error"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 6, CAST(N'Question-6' AS NVARCHAR(MAX)), CAST(N'Which exception is thrown when you run the following code?
int[] arr = new int[5];
System.out.println(arr[5]);' AS NVARCHAR(MAX)), CAST(N'["NullPointerException","ArrayIndexOutOfBoundsException","ArithmeticException","NumberFormatException"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 7, CAST(N'Question-7' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {1, 2, 3, 4, 5};
int sum = 0;
for (int i = 0; i < arr.length; i += 2) {
    sum += arr[i];
}
System.out.println(sum);' AS NVARCHAR(MAX)), CAST(N'["6","9","12","15"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 8, CAST(N'Question-8' AS NVARCHAR(MAX)), CAST(N'Which of the following is a valid array declaration in Java?
int a[] = new int[3];' AS NVARCHAR(MAX)), CAST(N'["int a[] = new int[3];","int a[3] = new int[3];","int a = new int[3];","int[] a = new int(3);"]' AS NVARCHAR(MAX)), 60, 1, 0, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 9, CAST(N'Question-9' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {3, 9, 2, 7};
int max = arr[0];
for (int i = 1; i < arr.length; i++) {
    if (arr[i] > max) max = arr[i];
}
System.out.println(max);' AS NVARCHAR(MAX)), CAST(N'["3","7","9","2"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Konnect Quiz' AS NVARCHAR(MAX)), 10, CAST(N'Question-10' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {1, 2, 3, 4};
int temp = arr[0];
arr[0] = arr[3];
arr[3] = temp;
System.out.println(arr[0] + " " + arr[3]);' AS NVARCHAR(MAX)), CAST(N'["1 4","4 1","4 4","1 1"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 1, CAST(N'Question-1' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {10, 20, 30, 40};
System.out.println(arr[1] + arr[2]);' AS NVARCHAR(MAX)), CAST(N'["30","40","50","60"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 2, CAST(N'Question-2' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {1, 2, 3, 4};
System.out.println(arr[arr[1]]);' AS NVARCHAR(MAX)), CAST(N'["2","3","4","Error"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 3, CAST(N'Question-3' AS NVARCHAR(MAX)), CAST(N'What is the default value of elements in a boolean array in Java?' AS NVARCHAR(MAX)), CAST(N'["true","false","null","0"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 4, CAST(N'Question-4' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {7, 8, 9};
System.out.println(arr[arr.length - 1]);' AS NVARCHAR(MAX)), CAST(N'["7","8","9","Error"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 5, CAST(N'Question-5' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {2, 4, 6};
arr[0] = arr[1] * arr[2];
System.out.println(arr[0]);' AS NVARCHAR(MAX)), CAST(N'["8","12","24","Error"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 6, CAST(N'Question-6' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {1, 2, 3, 4};
int sum = 0;
for (int i = 0; i < arr.length; i++) {
    sum += arr[i];
}
System.out.println(sum);' AS NVARCHAR(MAX)), CAST(N'["4","6","10","24"]' AS NVARCHAR(MAX)), 60, 1, 2, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 7, CAST(N'Question-7' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {5, 3, 8, 1, 9};
int min = arr[0];
for (int i = 1; i < arr.length; i++) {
    if (arr[i] < min) min = arr[i];
}
System.out.println(min);' AS NVARCHAR(MAX)), CAST(N'["1","3","5","9"]' AS NVARCHAR(MAX)), 60, 1, 0, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 8, CAST(N'Question-8' AS NVARCHAR(MAX)), CAST(N'Which of the following is a valid way to declare and initialize an array in Java?
int[] a = {1, 2, 3};' AS NVARCHAR(MAX)), CAST(N'["int[] a = {1, 2, 3};","int a = {1, 2, 3};","int[] a = new int[];","int a[] = new int(3);"]' AS NVARCHAR(MAX)), 60, 1, 0, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 9, CAST(N'Question-9' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {1, 2, 3};
for (int i = arr.length - 1; i >= 0; i--) {
    System.out.print(arr[i]);
}' AS NVARCHAR(MAX)), CAST(N'["123","321","312","Error"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Follow-Up Quiz' AS NVARCHAR(MAX)), 10, CAST(N'Question-10' AS NVARCHAR(MAX)), CAST(N'What is the output?
int arr[] = {1, 2, 3, 4, 6};
int count = 0;
for (int i = 0; i < arr.length; i++) {
    if (arr[i] % 2 == 0) count++;
}
System.out.println(count);' AS NVARCHAR(MAX)), CAST(N'["2","3","4","5"]' AS NVARCHAR(MAX)), 60, 1, 1, CAST(N'Single Choice' AS NVARCHAR(MAX)), CAST(N'[]' AS NVARCHAR(MAX)));
MERGE dbo.SessionQuizQuestions AS target
USING @Quizzes AS source ON target.SessionId = source.SessionId AND target.QuizType = source.QuizType AND target.DisplayOrder = source.DisplayOrder
WHEN MATCHED THEN UPDATE SET QuestionLabel = source.QuestionLabel, QuestionText = source.QuestionText, OptionsJson = source.OptionsJson, AnswerTimeSeconds = source.AnswerTimeSeconds, Marks = source.Marks, CorrectOptionIndex = source.CorrectOptionIndex, QuestionType = source.QuestionType, CorrectOptionIndexesJson = source.CorrectOptionIndexesJson, UpdatedAt = SYSUTCDATETIME()
WHEN NOT MATCHED THEN INSERT (SessionId, QuizType, DisplayOrder, QuestionLabel, QuestionText, OptionsJson, AnswerTimeSeconds, Marks, CorrectOptionIndex, QuestionType, CorrectOptionIndexesJson, UpdatedAt) VALUES (source.SessionId, source.QuizType, source.DisplayOrder, source.QuestionLabel, source.QuestionText, source.OptionsJson, source.AnswerTimeSeconds, source.Marks, source.CorrectOptionIndex, source.QuestionType, source.CorrectOptionIndexesJson, SYSUTCDATETIME());

DECLARE @Programming TABLE (SessionId NVARCHAR(30), ItemLabel NVARCHAR(100), Question NVARCHAR(MAX), StarterCode NVARCHAR(MAX), TestCasesJson NVARCHAR(MAX));
INSERT INTO @Programming (SessionId, ItemLabel, Question, StarterCode, TestCasesJson) VALUES
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Programming Assignment-1' AS NVARCHAR(MAX)), CAST(N'<article style="font-family:Arial,sans-serif;color:#172554;line-height:1.55">
<h2 style="margin:0 0 12px;color:#172554">Programming Assignment 1: Shop and Product (Association)</h2>
<p style="font-size:15px">Complete the Shop class to calculate a product bill. The supplied Product class and main method are provided in the starter code.</p>
<p><strong>Concept:</strong> The Shop receives a Product as a method argument; it does not keep a Product field.</p>
<h3>Requirements</h3><ul><li>Store shopName and initialize it in the constructor. Implement getShopName() and setShopName().</li><li>Implement calculateBill(Product product, int quantity). Calculate price × quantity.</li><li>For a quantity of 10 or more, apply a 10% discount.</li><li>Return 0 when the product is null, quantity is not positive, or price is not positive.</li><li>Round the result to two decimal places.</li></ul>
<h3>Input Format</h3><p>Four lines: shop name, product name (use NONE for a null product), unit price, and quantity.</p>
<h3>Output Format</h3><p>Print the product and bill. Print “Invalid order!” when calculateBill returns 0.</p>
<table style="border-collapse:collapse;width:100%;margin:12px 0"><thead><tr style="background:#eff6ff"><th style="border:1px solid #94a3b8;padding:8px;text-align:left">Sample Input</th><th style="border:1px solid #94a3b8;padding:8px;text-align:left">Expected Output</th></tr></thead><tbody><tr><td style="border:1px solid #94a3b8;padding:8px;vertical-align:top"><pre style="margin:0;white-space:pre-wrap">FreshMart
Rice
50.0
12</pre></td><td style="border:1px solid #94a3b8;padding:8px;vertical-align:top"><pre style="margin:0;white-space:pre-wrap">Product: Rice
Total Bill: $540.0</pre></td></tr></tbody></table>
</article>' AS NVARCHAR(MAX)), CAST(N'import java.util.Scanner;

class Product {
    private String productName;
    private double price;

    public Product(String productName, double price) {
        this.productName = productName;
        this.price = price;
    }

    public String getProductName() { return productName; }
    public void setProductName(String productName) { this.productName = productName; }
    public double getPrice() { return price; }
    public void setPrice(double price) { this.price = price; }
}

class Shop {
    private String shopName;

    public Shop(String shopName) {
        // TODO: initialize shopName
    }

    public String getShopName() {
        // TODO: return shopName
        return "";
    }

    public void setShopName(String shopName) {
        // TODO: update shopName
    }

    public double calculateBill(Product product, int quantity) {
        // TODO: validate, calculate any discount, and round to two decimals
        return 0;
    }
}

public class Main {
    public static void main(String[] args) {
        Scanner sc = new Scanner(System.in);
        String shopName = sc.nextLine();
        String productName = sc.nextLine();
        double price = Double.parseDouble(sc.nextLine());
        int quantity = Integer.parseInt(sc.nextLine());

        Shop shop = new Shop(shopName);
        Product product = productName.equals("NONE") ? null : new Product(productName, price);
        double bill = shop.calculateBill(product, quantity);
        if (bill <= 0) {
            System.out.println("Invalid order!");
        } else {
            System.out.println("Product: " + product.getProductName());
            System.out.println("Total Bill: $" + bill);
        }
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"FreshMart\nRice\n50.0\n12\n","output":"Product: Rice\nTotal Bill: $540.0"},{"testCaseId":"TC-002","input":"FreshMart\nOil\n120.5\n3\n","output":"Product: Oil\nTotal Bill: $361.5"},{"testCaseId":"TC-003","input":"FreshMart\nPasta\n2.25\n10\n","output":"Product: Pasta\nTotal Bill: $20.25"},{"testCaseId":"TC-004","input":"FreshMart\nPen\n10.0\n0\n","output":"Invalid order!"},{"testCaseId":"TC-005","input":"FreshMart\nNONE\n10.0\n1\n","output":"Invalid order!"}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Programming Assignment-2' AS NVARCHAR(MAX)), CAST(N'<article style="font-family:Arial,sans-serif;color:#172554;line-height:1.55">
<h2 style="margin:0 0 12px;color:#172554">Programming Assignment 2: Library and Books (Aggregation)</h2>
<p style="font-size:15px">Complete the Library class to count books by author and calculate the total price. The supplied Book class and main method are provided in the starter code.</p>
<p><strong>Concept:</strong> A Library stores a Book[] field. The books can exist independently of the Library.</p>
<h3>Requirements</h3><ul><li>Store libraryName and Book[] books, initialized by the constructor. Implement getters and setters for both fields.</li><li>Implement countBooksByAuthor(String author) using an exact, case-sensitive author match.</li><li>Implement getTotalPrice() to sum the prices of all non-null books.</li><li>If the array is null, return 0 from both methods. Skip null entries inside a non-null array.</li></ul>
<h3>Input Format</h3><p>The first line contains library name. The second line contains n. Each of the next n lines is title|author|price; use NULL for a null book. The final line is the author to count.</p>
<h3>Output Format</h3><p>Print Books by &lt;author&gt;: &lt;count&gt;, followed by Total value: &lt;sum&gt;.</p>
<table style="border-collapse:collapse;width:100%;margin:12px 0"><thead><tr style="background:#eff6ff"><th style="border:1px solid #94a3b8;padding:8px;text-align:left">Sample Input</th><th style="border:1px solid #94a3b8;padding:8px;text-align:left">Expected Output</th></tr></thead><tbody><tr><td style="border:1px solid #94a3b8;padding:8px;vertical-align:top"><pre style="margin:0;white-space:pre-wrap">City Library
3
Java Basics|Rao|450
OOP Concepts|Rao|520
Data Structures|Mehta|600
Rao</pre></td><td style="border:1px solid #94a3b8;padding:8px;vertical-align:top"><pre style="margin:0;white-space:pre-wrap">Books by Rao: 2
Total value: 1570.0</pre></td></tr></tbody></table>
</article>' AS NVARCHAR(MAX)), CAST(N'import java.util.Scanner;

class Book {
    private String title;
    private String author;
    private double price;

    public Book(String title, String author, double price) {
        this.title = title;
        this.author = author;
        this.price = price;
    }

    public String getTitle() { return title; }
    public void setTitle(String title) { this.title = title; }
    public String getAuthor() { return author; }
    public void setAuthor(String author) { this.author = author; }
    public double getPrice() { return price; }
    public void setPrice(double price) { this.price = price; }
}

class Library {
    private String libraryName;
    private Book[] books;

    public Library(String libraryName, Book[] books) {
        // TODO: initialize libraryName and books
    }

    public String getLibraryName() { return ""; } // TODO
    public void setLibraryName(String libraryName) { /* TODO */ }
    public Book[] getBooks() { return null; } // TODO
    public void setBooks(Book[] books) { /* TODO */ }

    public int countBooksByAuthor(String author) {
        // TODO: count exact, case-sensitive matches and skip nulls
        return 0;
    }

    public double getTotalPrice() {
        // TODO: total prices of non-null books; handle a null array
        return 0;
    }
}

public class Main {
    public static void main(String[] args) {
        Scanner sc = new Scanner(System.in);
        String libraryName = sc.nextLine();
        int n = Integer.parseInt(sc.nextLine());
        Book[] books = new Book[n];
        for (int i = 0; i < n; i++) {
            String row = sc.nextLine();
            if (row.equals("NULL")) continue;
            String[] fields = row.split("\\|", -1);
            books[i] = new Book(fields[0], fields[1], Double.parseDouble(fields[2]));
        }
        String author = sc.nextLine();
        Library library = new Library(libraryName, books);
        System.out.println("Books by " + author + ": " + library.countBooksByAuthor(author));
        System.out.println("Total value: " + library.getTotalPrice());
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"City Library\n3\nJava Basics|Rao|450\nOOP Concepts|Rao|520\nData Structures|Mehta|600\nRao\n","output":"Books by Rao: 2\nTotal value: 1570.0"},{"testCaseId":"TC-002","input":"City Library\n2\nJava Basics|Rao|450\nOOP Concepts|Rao|520\nrao\n","output":"Books by rao: 0\nTotal value: 970.0"},{"testCaseId":"TC-003","input":"City Library\n3\nJava Basics|Rao|450\nNULL\nData Structures|Mehta|600\nMehta\n","output":"Books by Mehta: 1\nTotal value: 1050.0"},{"testCaseId":"TC-004","input":"City Library\n0\nRao\n","output":"Books by Rao: 0\nTotal value: 0.0"}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Programming Assignment-3' AS NVARCHAR(MAX)), CAST(N'<article style="font-family:Arial,sans-serif;color:#172554;line-height:1.55">
<h2 style="margin:0 0 12px;color:#172554">Programming Assignment 3: SavingsAccount (Inheritance)</h2>
<p style="font-size:15px">Complete SavingsAccount with an interest rate and minimum-balance withdrawal rule. The supplied Account class and main method are provided in the starter code.</p>
<p><strong>Concept:</strong> SavingsAccount extends Account and reuses Account.withdraw() for the balance update.</p>
<h3>Requirements</h3><ul><li>Extend Account. Initialize account number and balance through super(accountNo, balance), then store interestRate.</li><li>Implement getInterestRate(), setInterestRate(), and calculateInterest() as balance × interestRate / 100.</li><li>Override withdraw(amount). Allow a withdrawal only when amount is positive, it does not exceed the balance, and at least 1000 remains.</li><li>Use getBalance() to read the private balance and super.withdraw(amount) to make an allowed withdrawal.</li><li>A rejected withdrawal must leave the balance unchanged.</li></ul>
<h3>Input Format</h3><p>Line 1: regular account number, balance, and withdrawal amount. Line 2: savings account number, balance, and interest rate. Line 3: number of savings withdrawals. Each following line contains one withdrawal amount.</p>
<h3>Output Format</h3><p>Print whether the regular account withdrawal succeeded and its balance. Then print each savings withdrawal result and balance, followed by the calculated interest.</p>
<table style="border-collapse:collapse;width:100%;margin:12px 0"><thead><tr style="background:#eff6ff"><th style="border:1px solid #94a3b8;padding:8px;text-align:left">Sample Input</th><th style="border:1px solid #94a3b8;padding:8px;text-align:left">Expected Output</th></tr></thead><tbody><tr><td style="border:1px solid #94a3b8;padding:8px;vertical-align:top"><pre style="margin:0;white-space:pre-wrap">A101 5000 4500
S201 5000 4
2
4500
3000</pre></td><td style="border:1px solid #94a3b8;padding:8px;vertical-align:top"><pre style="margin:0;white-space:pre-wrap">Account withdraw 4500.0: true
Account balance: 500.0
Savings withdraw 4500.0: false
Savings balance: 5000.0
Savings withdraw 3000.0: true
Savings balance: 2000.0
Interest: 80.0</pre></td></tr></tbody></table>
</article>' AS NVARCHAR(MAX)), CAST(N'import java.util.Scanner;

class Account {
    private String accountNo;
    private double balance;

    public Account(String accountNo, double balance) {
        this.accountNo = accountNo;
        this.balance = balance;
    }

    public String getAccountNo() { return accountNo; }
    public double getBalance() { return balance; }

    public boolean withdraw(double amount) {
        if (amount > 0 && amount <= balance) {
            balance -= amount;
            return true;
        }
        return false;
    }
}

class SavingsAccount extends Account {
    private double interestRate;

    public SavingsAccount(String accountNo, double balance, double interestRate) {
        // TODO: call super(...) first, then initialize interestRate
        super(accountNo, balance);
    }

    public double getInterestRate() { return 0; } // TODO
    public void setInterestRate(double interestRate) { /* TODO */ }

    public double calculateInterest() {
        // TODO: balance * interestRate / 100
        return 0;
    }

    @Override
    public boolean withdraw(double amount) {
        // TODO: preserve at least 1000 and use super.withdraw to deduct
        return false;
    }
}

public class Main {
    public static void main(String[] args) {
        Scanner sc = new Scanner(System.in);
        String accountNo = sc.next();
        double balance = sc.nextDouble();
        double regularWithdrawal = sc.nextDouble();
        Account account = new Account(accountNo, balance);
        System.out.println("Account withdraw " + regularWithdrawal + ": " + account.withdraw(regularWithdrawal));
        System.out.println("Account balance: " + account.getBalance());

        String savingsNo = sc.next();
        double savingsBalance = sc.nextDouble();
        double rate = sc.nextDouble();
        SavingsAccount savings = new SavingsAccount(savingsNo, savingsBalance, rate);
        int n = sc.nextInt();
        for (int i = 0; i < n; i++) {
            double amount = sc.nextDouble();
            boolean success = savings.withdraw(amount);
            System.out.println("Savings withdraw " + amount + ": " + success);
            System.out.println("Savings balance: " + savings.getBalance());
        }
        System.out.println("Interest: " + savings.calculateInterest());
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"A101 5000 4500\nS201 5000 4\n2\n4500\n3000\n","output":"Account withdraw 4500.0: true\nAccount balance: 500.0\nSavings withdraw 4500.0: false\nSavings balance: 5000.0\nSavings withdraw 3000.0: true\nSavings balance: 2000.0\nInterest: 80.0"},{"testCaseId":"TC-002","input":"A102 5000 1\nS202 5000 5\n1\n4000\n","output":"Account withdraw 1.0: true\nAccount balance: 4999.0\nSavings withdraw 4000.0: true\nSavings balance: 1000.0\nInterest: 50.0"},{"testCaseId":"TC-003","input":"A103 2500 3000\nS203 2500 4\n2\n1500\n-10\n","output":"Account withdraw 3000.0: false\nAccount balance: 2500.0\nSavings withdraw 1500.0: true\nSavings balance: 1000.0\nSavings withdraw -10.0: false\nSavings balance: 1000.0\nInterest: 40.0"},{"testCaseId":"TC-004","input":"A104 1000 0\nS204 1200 2.5\n1\n201\n","output":"Account withdraw 0.0: false\nAccount balance: 1000.0\nSavings withdraw 201.0: false\nSavings balance: 1200.0\nInterest: 30.0"}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Programming Exercise-1' AS NVARCHAR(MAX)), CAST(N'<h2>Exercise 1: Association - Teacher and Student</h2>
<p>A teacher gives grades to students. Implement the incomplete <code>Teacher</code> class. The provided <code>Student</code> class stores a student''s name and marks.</p>
<h3>Requirements</h3>
<ul>
  <li><code>Teacher</code> must store <code>teacherName</code> and initialize it through its constructor.</li>
  <li>Implement <code>giveGrade(Student student)</code>. Return <strong>A</strong> for marks 75-100, <strong>B</strong> for marks 50-74, and <strong>C</strong> for marks 0-49.</li>
  <li>Return <strong>Invalid</strong> when the student is <code>null</code> or marks are outside 0-100.</li>
  <li>Complete the getter and setter for <code>teacherName</code>.</li>
  <li>This is an association: <code>Teacher</code> must not store a <code>Student</code>; it receives one as a method argument.</li>
</ul>
<h3>Input Format</h3>
<p>The first line contains <code>n</code>, the number of students. Each of the next <code>n</code> lines contains a single-word student name followed by an integer mark.</p>
<h3>Output Format</h3>
<p>For every student, print <code>name: grade</code> on a separate line.</p>
<h3>Sample Input</h3><pre>3
Asha 82
Ravi 60
Meena 35</pre>
<h3>Sample Output</h3><pre>Asha: A
Ravi: B
Meena: C</pre>
<h3>Hints</h3>
<ul>
  <li>Validate the student reference and marks before applying the grade ranges.</li>
  <li>Check the ranges from highest to lowest.</li>
</ul>' AS NVARCHAR(MAX)), CAST(N'import java.util.*;

class Student {
    private String name;
    private int marks;

    public Student(String name, int marks) {
        this.name = name;
        this.marks = marks;
    }

    public String getName() { return name; }
    public void setName(String name) { this.name = name; }
    public int getMarks() { return marks; }
    public void setMarks(int marks) { this.marks = marks; }
}

class Teacher {
    private String teacherName;

    public Teacher(String teacherName) {
        // TODO: initialize teacherName
    }

    public String giveGrade(Student student) {
        // TODO: validate the student and return A, B, C, or Invalid
        return "";
    }

    public String getTeacherName() {
        // TODO: return the teacher name
        return "";
    }

    public void setTeacherName(String teacherName) {
        // TODO: update the teacher name
    }
}

public class Main {
    public static void main(String[] args) {
        Scanner sc = new Scanner(System.in);
        if (!sc.hasNextInt()) return;
        int n = sc.nextInt();
        Teacher teacher = new Teacher("Anita");
        for (int i = 0; i < n; i++) {
            String name = sc.next();
            int marks = sc.nextInt();
            Student student = new Student(name, marks);
            System.out.println(name + ": " + teacher.giveGrade(student));
        }
    }
}
' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-1","input":"3\nAsha 82\nRavi 60\nMeena 35\n","output":"Asha: A\nRavi: B\nMeena: C"},{"testCaseId":"TC-2","input":"4\nPerfect 100\nAStart 75\nBEnd 74\nBStart 50\n","output":"Perfect: A\nAStart: A\nBEnd: B\nBStart: B"},{"testCaseId":"TC-3","input":"3\nCEnd 49\nZero 0\nBelow -1\n","output":"CEnd: C\nZero: C\nBelow: Invalid"},{"testCaseId":"TC-4","input":"3\nAbove 101\nHigh 99\nMid 55\n","output":"Above: Invalid\nHigh: A\nMid: B"},{"testCaseId":"TC-5","input":"1\nBoundary 75\n","output":"Boundary: A"}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Programming Exercise-2' AS NVARCHAR(MAX)), CAST(N'<h2>Exercise 2: Aggregation - Employee Has an Address</h2>
<p>Implement the incomplete <code>Employee</code> class. The provided <code>Address</code> class represents an address owned independently of the employee.</p>
<h3>Requirements</h3>
<ul>
  <li><code>Employee</code> must store <code>name</code> and an <code>Address</code> object and initialize both through its constructor.</li>
  <li>Implement <code>isLocal(String city)</code> using an exact, case-sensitive city comparison.</li>
  <li>Return <code>false</code> when the employee''s address, address city, or supplied city is <code>null</code>.</li>
  <li>Complete the getters and setters for both fields.</li>
  <li>This is aggregation: <code>Address</code> is a member of <code>Employee</code>, but it can exist independently.</li>
</ul>
<h3>Input Format</h3>
<p>Four lines: employee name, street, address city, and city to check. Enter <code>NONE</code> as the address city to represent a missing address.</p>
<h3>Output Format</h3>
<p>Print <code>name lives in city: true</code> or <code>name lives in city: false</code>.</p>
<h3>Sample Input</h3><pre>Kiran
12 MG Road
Pune
Pune</pre>
<h3>Sample Output</h3><pre>Kiran lives in Pune: true</pre>
<h3>Hints</h3>
<ul>
  <li>Perform all required null checks before calling <code>equals</code>.</li>
  <li><code>Pune</code> and <code>pune</code> are different because matching is case-sensitive.</li>
</ul>' AS NVARCHAR(MAX)), CAST(N'import java.util.*;

class Address {
    private String street;
    private String city;

    public Address(String street, String city) {
        this.street = street;
        this.city = city;
    }

    public String getStreet() { return street; }
    public void setStreet(String street) { this.street = street; }
    public String getCity() { return city; }
    public void setCity(String city) { this.city = city; }
}

class Employee {
    private String name;
    private Address address;

    public Employee(String name, Address address) {
        // TODO: initialize name and address
    }

    public boolean isLocal(String city) {
        // TODO: return true only for an exact city match
        return false;
    }

    public String getName() { return ""; } // TODO
    public void setName(String name) { /* TODO */ }
    public Address getAddress() { return null; } // TODO
    public void setAddress(Address address) { /* TODO */ }
}

public class Main {
    public static void main(String[] args) {
        Scanner sc = new Scanner(System.in);
        if (!sc.hasNextLine()) return;
        String name = sc.nextLine();
        String street = sc.hasNextLine() ? sc.nextLine() : "";
        String addressCity = sc.hasNextLine() ? sc.nextLine() : "NONE";
        String queryCity = sc.hasNextLine() ? sc.nextLine() : "";
        Address address = addressCity.equals("NONE") ? null : new Address(street, addressCity);
        Employee employee = new Employee(name, address);
        System.out.println(name + " lives in " + queryCity + ": " + employee.isLocal(queryCity));
    }
}
' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-1","input":"Kiran\n12 MG Road\nPune\nPune\n","output":"Kiran lives in Pune: true"},{"testCaseId":"TC-2","input":"Kiran\n12 MG Road\nPune\nDelhi\n","output":"Kiran lives in Delhi: false"},{"testCaseId":"TC-3","input":"Divya\nNo address\nNONE\nPune\n","output":"Divya lives in Pune: false"},{"testCaseId":"TC-4","input":"Casey\n1 Park Road\npune\nPune\n","output":"Casey lives in Pune: false"},{"testCaseId":"TC-5","input":"Nila\n7 Lake View\nMysuru\nMysuru\n","output":"Nila lives in Mysuru: true"}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Programming Exercise-3' AS NVARCHAR(MAX)), CAST(N'<h2>Exercise 3: Inheritance - Employee and Manager</h2>
<p>Complete the <code>Manager</code> subclass. The provided <code>Employee</code> class returns an employee''s base salary.</p>
<h3>Requirements</h3>
<ul>
  <li><code>Manager</code> must extend <code>Employee</code> and store a <code>bonus</code>.</li>
  <li>The constructor must initialize inherited data using <code>super(name, baseSalary)</code> and initialize the bonus.</li>
  <li>Override <code>calculateSalary()</code> to return base salary plus bonus.</li>
  <li>Complete the getter and setter for bonus.</li>
  <li>The supplied <code>Main</code> stores both employees and managers in an <code>Employee[]</code> to demonstrate runtime polymorphism.</li>
</ul>
<h3>Input Format</h3>
<p>The first line contains <code>n</code>. Each remaining line begins with <code>E</code> or <code>M</code>. An employee line is <code>E name baseSalary</code>; a manager line is <code>M name baseSalary bonus</code>.</p>
<h3>Output Format</h3>
<p>Print <code>name: calculatedSalary</code> for every record.</p>
<h3>Sample Input</h3><pre>3
E Ravi 30000
M Sita 50000 10000
M Arjun 40000 5000</pre>
<h3>Sample Output</h3><pre>Ravi: 30000.0
Sita: 60000.0
Arjun: 45000.0</pre>
<h3>Hints</h3>
<ul>
  <li>A call to <code>super(...)</code> must be the first constructor statement.</li>
  <li><code>baseSalary</code> is private; use the inherited getter.</li>
  <li>Use <code>@Override</code> for the manager''s salary calculation.</li>
</ul>' AS NVARCHAR(MAX)), CAST(N'import java.util.*;

class Employee {
    private String name;
    private double baseSalary;

    public Employee(String name, double baseSalary) {
        this.name = name;
        this.baseSalary = baseSalary;
    }

    public String getName() { return name; }
    public void setName(String name) { this.name = name; }
    public double getBaseSalary() { return baseSalary; }
    public void setBaseSalary(double baseSalary) { this.baseSalary = baseSalary; }
    public double calculateSalary() { return baseSalary; }
}

class Manager extends Employee {
    private double bonus;

    public Manager(String name, double baseSalary, double bonus) {
        super(name, baseSalary);
        // TODO: initialize bonus
    }

    @Override
    public double calculateSalary() {
        // TODO: return base salary plus bonus
        return 0.0;
    }

    public double getBonus() { return 0.0; } // TODO
    public void setBonus(double bonus) { /* TODO */ }
}

public class Main {
    public static void main(String[] args) {
        Scanner sc = new Scanner(System.in);
        if (!sc.hasNextInt()) return;
        int n = sc.nextInt();
        Employee[] staff = new Employee[n];
        for (int i = 0; i < n; i++) {
            String type = sc.next();
            String name = sc.next();
            double baseSalary = sc.nextDouble();
            staff[i] = type.equals("M")
                ? new Manager(name, baseSalary, sc.nextDouble())
                : new Employee(name, baseSalary);
        }
        for (Employee employee : staff) {
            System.out.println(employee.getName() + ": " + employee.calculateSalary());
        }
    }
}
' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-1","input":"3\nE Ravi 30000\nM Sita 50000 10000\nM Arjun 40000 5000\n","output":"Ravi: 30000.0\nSita: 60000.0\nArjun: 45000.0"},{"testCaseId":"TC-2","input":"2\nE Ana 0\nM Bo 100 0\n","output":"Ana: 0.0\nBo: 100.0"},{"testCaseId":"TC-3","input":"1\nM Mira 1234.5 65.5\n","output":"Mira: 1300.0"},{"testCaseId":"TC-4","input":"3\nM Dev 25000 2500\nE Isha 27500\nM Noor 32000 8000\n","output":"Dev: 27500.0\nIsha: 27500.0\nNoor: 40000.0"},{"testCaseId":"TC-5","input":"2\nE Sam 99999.99\nM Tara 99999.99 0.01\n","output":"Sam: 99999.99\nTara: 100000.0"}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Programming Assignment-1' AS NVARCHAR(MAX)), CAST(N'Find the next 10 prime numbers
Find the next 10 prime numbers starting from the number passed as parameter to the findPrimes() method. Include the number passed if it is prime. Return an int array containing all the primes. Test the functionality using the main method.
Hint: A prime number is greater than 1 and divisible only by 1 and itself.
Sample Input:
10
Expected Output:
11 13 17 19 23 29 31 37 41 43' AS NVARCHAR(MAX)), CAST(N'class Assignment1 {

    public static int[] findPrimes(int start) {
        // Implement logic here
        return null;
    }

    public static void main(String[] args) {
        int start = 10;
        int[] primes = findPrimes(start);

        for (int i = 0; i < primes.length; i++) {
            System.out.println(primes[i]);
        }
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"10","output":"11 13 17 19 23 29 31 37 41 43"},{"testCaseId":"TC-002","input":"2","output":"2 3 5 7 11 13 17 19 23 29"},{"testCaseId":"TC-003","input":"11","output":"11 13 17 19 23 29 31 37 41 43"},{"testCaseId":"TC-004","input":"20","output":"23 29 31 37 41 43 47 53 59 61"},{"testCaseId":"TC-005","input":"100","output":"101 103 107 109 113 127 131 137 139 149"}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Programming Assignment-2' AS NVARCHAR(MAX)), CAST(N'Get even numbers only
Return a new array containing only the even numbers from the given array.
Sample Input:
1 2 3 4 5 6 7 8
Expected Output:
2 4 6 8' AS NVARCHAR(MAX)), CAST(N'class Assignment2 {

    public static int[] getEvenNumbers(int[] arr) {
        // Implement logic here
        return null;
    }

    public static void main(String[] args) {
        int[] arr = {1, 2, 3, 4, 5, 6, 7, 8};
        int[] result = getEvenNumbers(arr);

        for (int i = 0; i < result.length; i++) {
            System.out.println(result[i]);
        }
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"1 2 3 4 5 6 7 8","output":"2 4 6 8"},{"testCaseId":"TC-002","input":"1 3 5 7","output":""},{"testCaseId":"TC-003","input":"-4 -3 -2 -1 0 1 2","output":"-4 -2 0 2"},{"testCaseId":"TC-004","input":"2 4 6 8","output":"2 4 6 8"},{"testCaseId":"TC-005","input":"9","output":""}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Programming Assignment-3' AS NVARCHAR(MAX)), CAST(N'Remove elements divisible by a given number
Return a new array after removing all elements that are divisible by a given number.
Sample Input:
Array: 1 2 3 4 5 6 7 8 9 10
Divisor: 3
Expected Output:
1 2 4 5 7 8 10' AS NVARCHAR(MAX)), CAST(N'class Assignment3 {

    public static int[] removeDivisible(int[] arr, int divisor) {
        // Implement logic here
        return null;
    }

    public static void main(String[] args) {
        int[] arr = {1, 2, 3, 4, 5, 6, 7, 8, 9, 10};
        int divisor = 3;

        int[] result = removeDivisible(arr, divisor);

        for (int i = 0; i < result.length; i++) {
            System.out.println(result[i]);
        }
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"Array: 1 2 3 4 5 6 7 8 9 10\nDivisor: 3","output":"1 2 4 5 7 8 10"},{"testCaseId":"TC-002","input":"Array: 2 4 6\nDivisor: 1","output":""},{"testCaseId":"TC-003","input":"Array: -6 -5 -4 -3 0 3 4\nDivisor: 2","output":"-5 -3 3"},{"testCaseId":"TC-004","input":"Array: 1 2 4 5 7\nDivisor: 3","output":"1 2 4 5 7"},{"testCaseId":"TC-005","input":"Array: 14 21 28 35\nDivisor: 7","output":""}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Programming Assignment-4' AS NVARCHAR(MAX)), CAST(N'Remove all occurrences of the largest element
Return a new array after removing all occurrences of the largest element.
Sample Input:
4 9 2 9 6
Expected Output:
4 2 6' AS NVARCHAR(MAX)), CAST(N'class Assignment4 {

    public static int[] removeLargest(int[] arr) {
        // Implement logic here
        return null;
    }

    public static void main(String[] args) {
        int[] arr = {4, 9, 2, 9, 6};
        int[] result = removeLargest(arr);

        for (int i = 0; i < result.length; i++) {
            System.out.println(result[i]);
        }
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"4 9 2 9 6","output":"4 2 6"},{"testCaseId":"TC-002","input":"1 2 3 4 5","output":"1 2 3 4"},{"testCaseId":"TC-003","input":"-10 -3 -10 -1","output":"-10 -3 -10"},{"testCaseId":"TC-004","input":"7 7 7","output":""},{"testCaseId":"TC-005","input":"5","output":""}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Programming Assignment-5' AS NVARCHAR(MAX)), CAST(N'Get elements that appear exactly once
Return a new array containing only the elements that appear exactly once in the given array.
Sample Input:
1 2 2 3 4 4 5
Expected Output:
1 3 5' AS NVARCHAR(MAX)), CAST(N'class Assignment5 {

    public static int[] getUniqueElements(int[] arr) {
        // Implement logic here
        return null;
    }

    public static void main(String[] args) {
        int[] arr = {1, 2, 2, 3, 4, 4, 5};
        int[] result = getUniqueElements(arr);

        for (int i = 0; i < result.length; i++) {
            System.out.println(result[i]);
        }
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"1 2 2 3 4 4 5","output":"1 3 5"},{"testCaseId":"TC-002","input":"5 4 3","output":"5 4 3"},{"testCaseId":"TC-003","input":"1 1 2 2 3 3","output":""},{"testCaseId":"TC-004","input":"-2 -2 0 1 0 3 3 4","output":"1 4"},{"testCaseId":"TC-005","input":"9","output":"9"}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Programming Exercise-1' AS NVARCHAR(MAX)), CAST(N'<b><span style="font-size: 18px;">Find the next 10 multiples of 7</span></b><div>Find the next 10 numbers divisible by 7, starting from the number passed as parameter to the findMultiplesOfSeven() method. Include the number passed if it is divisible by 7. Return an int array containing all the numbers. Test the functionality using the main method.&nbsp;<div><b style="font-family: inherit;">Sample Input:
</b><span style="font-family: inherit;">20&nbsp;</span></div><div><b style="font-family: inherit;">Expected Output:
</b><span style="font-family: inherit;">21 28 35 42 49 56 63 70 77 84</span></div></div>' AS NVARCHAR(MAX)), CAST(N'class Assignment1 {

    public static int[] findMultiplesOfSeven(int start) {
        // Implement logic here
        return null;
    }

    public static void main(String[] args) {
        int start = 20;
        int[] result = findMultiplesOfSeven(start);

        for (int i = 0; i < result.length; i++) {
            System.out.println(result[i]);
        }
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"20","output":"21 28 35 42 49 56 63 70 77 84"},{"testCaseId":"TC-2","input":"1","output":"7 14 21 28 35 42 49 56 63 70"},{"testCaseId":"TC-3","input":"7","output":"7 14 21 28 35 42 49 56 63 70"},{"testCaseId":"TC-4","input":"100","output":"105 112 119 126 133 140 147 154 161 168"},{"testCaseId":"TC-5","input":"0","output":"0 7 14 21 28 35 42 49 56 63"}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Programming Exercise-2' AS NVARCHAR(MAX)), CAST(N'<span style="font-size: 18px;"><b style="">Remove elements greater than a given limit&nbsp;</b>&nbsp;</span><div>Return a new array after removing all elements that are greater than a given limit.&nbsp;<div><b style="font-family: inherit;">Sample Input:
Array: </b><span style="font-family: inherit;">5 12 8 20 3 15
Limit: 10&nbsp;</span></div><div><b style="font-family: inherit;">Expected Output:</b><span style="font-family: inherit;">
5 8 3</span></div></div>' AS NVARCHAR(MAX)), CAST(N'class Assignment2 {

    public static int[] removeGreaterThan(int[] arr, int limit) {
        // Implement logic here
        return null;
    }

    public static void main(String[] args) {
        int[] arr = {5, 12, 8, 20, 3, 15};
        int limit = 10;

        int[] result = removeGreaterThan(arr, limit);

        for (int i = 0; i < result.length; i++) {
            System.out.println(result[i]);
        }
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"Array: 5 12 8 20 3 15\nLimit: 10","output":"5 8 3"},{"testCaseId":"TC-002","input":"Array: 2 4 6 8\nLimit: 10","output":"2 4 6 8"},{"testCaseId":"TC-003","input":"Array: -5 10 15 -2 5\nLimit: 5","output":"-5 -2 5"},{"testCaseId":"TC-004","input":"Array: 2 4 6 8\nLimit: 10","output":"2 4 6 8"},{"testCaseId":"TC-005","input":"Array: -5 0 15 -2 5 20\nLimit: 5","output":"-5 0 -2 5"}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Programming Exercise-3' AS NVARCHAR(MAX)), CAST(N'<b><span style="font-size: 18px;">Remove all zeros&nbsp;</span></b><div>Return a new array after removing all zeros.&nbsp;<div><b style="font-family: inherit;">Sample Input:</b><span style="font-family: inherit;">
0 1 0 2 3 0 4</span></div><div><b style="font-family: inherit;">Expected Output:
</b><span style="font-family: inherit;">1 2 3 4</span></div></div>' AS NVARCHAR(MAX)), CAST(N'class Assignment3 {

    public static int[] removeZeros(int[] arr) {
        // Implement logic here
        return null;
    }

    public static void main(String[] args) {
        int[] arr = {0, 1, 0, 2, 3, 0, 4};
        int[] result = removeZeros(arr);

        for (int i = 0; i < result.length; i++) {
            System.out.println(result[i]);
        }
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"0 1 0 2 3 0 4","output":"1 2 3 4"},{"testCaseId":"TC-2","input":"0 0 5 10 0 0","output":"5 10"},{"testCaseId":"TC-3","input":"1 2 3 4 5","output":"1 2 3 4 5"},{"testCaseId":"TC-4","input":"7 0 0 0 8 9","output":"7 8 9"},{"testCaseId":"TC-5","input":"-5 0 -3 0 0 2 -1","output":"-5 -3 2 -1"}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Programming Exercise-4' AS NVARCHAR(MAX)), CAST(N'<span style="font-size: 18px;"><b style="">Remove all occurrences of the smallest element</b></span><div>Return a new array after removing all occurrences of the smallest element.&nbsp;<div><div><b>Sample Input:</b>
4 1 7 1 5&nbsp;</div><div><b style="font-family: inherit;">Expected Output:
</b><span style="font-family: inherit;">4 7 5</span></div></div></div>' AS NVARCHAR(MAX)), CAST(N'class Assignment4 {

    public static int[] removeSmallest(int[] arr) {
        // Implement logic here
        return null;
    }

    public static void main(String[] args) {
        int[] arr = {4, 1, 7, 1, 5};
        int[] result = removeSmallest(arr);

        for (int i = 0; i < result.length; i++) {
            System.out.println(result[i]);
        }
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"4 1 7 1 5","output":"4 7 5"},{"testCaseId":"TC-2","input":"10 5 8 12 6","output":"10 8 12 6"},{"testCaseId":"TC-3","input":"-3 2 -3 7 0 -3 4","output":"2 7 0 4"},{"testCaseId":"TC-4","input":"1 2 3 4 5","output":"2 3 4 5"},{"testCaseId":"TC-5","input":"3 3 3 3","output":""}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Programming Exercise-5' AS NVARCHAR(MAX)), CAST(N'<b><span style="font-size: 18px;">Get the elements that appear more than once</span></b><div>Return a new array containing the elements that appear more than once in the given array. Each such element should appear only once in the result.&nbsp;<div><b style="font-family: inherit;">Sample Input:</b><span style="font-family: inherit;">
1 2 2 3 4 4 4 5&nbsp;</span></div><div><b style="font-family: inherit;">Expected Output:
</b><span style="font-family: inherit;">2 4</span></div></div>' AS NVARCHAR(MAX)), CAST(N'class Assignment5 {

    public static int[] getRepeatedElements(int[] arr) {
        // Implement logic here
        return null;
    }

    public static void main(String[] args) {
        int[] arr = {1, 2, 2, 3, 4, 4, 4, 5};
        int[] result = getRepeatedElements(arr);

        for (int i = 0; i < result.length; i++) {
            System.out.println(result[i]);
        }
    }
}' AS NVARCHAR(MAX)), CAST(N'[{"testCaseId":"TC-001","input":"1 2 2 3 4 4 4 5","output":"2 4"},{"testCaseId":"TC-2","input":"7 7 7 7","output":"7"},{"testCaseId":"TC-3","input":"1 1 2 2 3 3","output":"1 2 3"},{"testCaseId":"TC-4","input":"1 -1 0 2 2 -1","output":"-1 2"},{"testCaseId":"TC-5","input":"5 5 5 5 3 3 8","output":"5 3"}]' AS NVARCHAR(MAX)));
MERGE dbo.SessionProgrammingExercises AS target
USING @Programming AS source ON target.SessionId = source.SessionId AND target.ItemLabel = source.ItemLabel
WHEN MATCHED THEN UPDATE SET Question = source.Question, StarterCode = source.StarterCode, TestCasesJson = source.TestCasesJson, UpdatedAt = SYSUTCDATETIME()
WHEN NOT MATCHED THEN INSERT (SessionId, ItemLabel, Question, StarterCode, TestCasesJson, UpdatedAt) VALUES (source.SessionId, source.ItemLabel, source.Question, source.StarterCode, source.TestCasesJson, SYSUTCDATETIME());

DECLARE @Descriptive TABLE (SessionId NVARCHAR(30), ItemLabel NVARCHAR(100), QuestionsJson NVARCHAR(MAX));
INSERT INTO @Descriptive (SessionId, ItemLabel, QuestionsJson) VALUES
(CAST(N'DSA-S2' AS NVARCHAR(MAX)), CAST(N'Descriptive Assignment-1' AS NVARCHAR(MAX)), CAST(N'[{"questionLabel":"Question-1","answerLabel":"Answer-1","questionText":"Which keyword is used to establish an \"Is-a\" relationship in Java, and what is the specific term for this type of relationship?","answerText":"The keyword is `extends` (or `implements` for interfaces), and this type of relationship is called Inheritance.","testAnswerText":""},{"questionLabel":"Question-2","answerLabel":"Answer-2","questionText":"What type of class relationship is represented by a \"Library having many Book objects\", and why is it classified this way?","answerText":"It represents Aggregation. It is classified this way because it is a weak \"Has-a\" relationship where a reference variable of one class is a member of another, and the part (Book) can exist independently of the whole (Library).","testAnswerText":""},{"questionLabel":"Question-3","answerLabel":"Answer-3","questionText":"Explain the key difference in \"Lifecycle\" between Aggregation and Composition, and provide a specific example for each.","answerText":"In Aggregation, the part''s lifecycle is independent of the whole (weak \"Has-a\"), with the example being Department and Employee. In Composition, the part''s lifecycle depends on the whole (strong \"Has-a\"), meaning if the whole is destroyed, the parts are destroyed too, with the example being House and Room.","testAnswerText":""},{"questionLabel":"Question-4","answerLabel":"Answer-4","questionText":"What is the exact order of constructor execution when a child class is instantiated, and are private members of the parent class directly accessible in the subclass?","answerText":"The parent constructor runs first, and then the child constructor runs. Private members of the parent class are not directly accessible in the subclass.","testAnswerText":""},{"questionLabel":"Question-5","answerLabel":"Answer-5","questionText":"Analyze the following scenario using the standard relationship rules: A School uses a Printer to print documents, the School has multiple Department objects, and a ScienceTeacher is a type of Teacher. Identify the three specific class relationships present and justify each.","answerText":"Association (\"Uses\"): School uses Printer, as they have independent lifecycles and neither owns the other. Aggregation (\"Has-a\"): School has Department objects, as it involves a reference variable as a member where the part can exist independently of the whole. Inheritance (\"Is-a\"): ScienceTeacher is a Teacher, as the child class acquires the properties and behaviors of the parent class (implying the use of the `extends` keyword).","testAnswerText":""}]' AS NVARCHAR(MAX))),
(CAST(N'DSA-S3' AS NVARCHAR(MAX)), CAST(N'Descriptive Assignment-1' AS NVARCHAR(MAX)), CAST(N'[{"questionLabel":"Question-1","answerLabel":"Answer-1","questionText":"What is the default value of an uninitialized element in an `int` array, and what is the correct syntax to access the size of an array named `arr`?","answerText":"The default value is `0`. The size is accessed using the property `arr.length` (without parentheses).","testAnswerText":""},{"questionLabel":"Question-2","answerLabel":"Answer-2","questionText":"If an array is created with `int[] arr = new int[5];`, what happens if the code tries to execute `System.out.println(arr[5]);`? Name the specific exception thrown and explain why it occurs.","answerText":"It throws an `ArrayIndexOutOfBoundsException` at runtime. This occurs because valid indexes for an array of size 5 are 0 to 4, and index 5 is out of bounds.","testAnswerText":""},{"questionLabel":"Question-3","answerLabel":"Answer-3","questionText":"Given the array `int[] arr = {2, 4, 6, 8};`, what is the output of `System.out.println(arr[arr[1] - 1]);`? Explain the step-by-step evaluation based on the tracing tips in the notes.","answerText":"The output is `6`. Step-by-step evaluation: First, work from the inside out and find `arr[1]`, which is `4`. Then subtract 1 to get the index `3`. Finally, evaluate `arr[3]`, which is `6`.","testAnswerText":""},{"questionLabel":"Question-4","answerLabel":"Answer-4","questionText":"According to the notes, why is it impossible to delete an element from an array \"in place\", and what is the standard \"two-pass approach\" used to solve \"remove element\" exercises?","answerText":"It is impossible because arrays in Java have a fixed size that cannot change after creation. The two-pass approach is: Pass 1 counts how many elements satisfy the condition to be kept (to create a new array of that exact size). Pass 2 copies the kept elements into the new array using a separate index.","testAnswerText":""},{"questionLabel":"Question-5","answerLabel":"Answer-5","questionText":"You are tasked with writing a method that finds the next 15 leap years starting from a given year. Based on the session notes, which loop structure (`for` or `while`) should you use and why? Additionally, provide the exact boolean condition used to check if a year is a leap year.","answerText":"You should use a `while` loop because you do not know how many years must be checked before finding exactly 15 matches (the number of iterations is unknown). The exact boolean condition is: `(year % 4 == 0 && year % 100 != 0) || (year % 400 == 0)`.","testAnswerText":""}]' AS NVARCHAR(MAX)));
DECLARE @DescriptiveRow INT = 1, @DescriptiveCount INT = (SELECT COUNT(*) FROM @Descriptive);
DECLARE @DescriptiveSession NVARCHAR(30), @DescriptiveLabel NVARCHAR(100), @IncomingQuestions NVARCHAR(MAX), @CurrentQuestions NVARCHAR(MAX), @IncomingQuestion NVARCHAR(MAX);
DECLARE @QuestionIndex INT, @QuestionCount INT, @NextQuestionNumber INT;
WHILE @DescriptiveRow <= @DescriptiveCount
BEGIN
    SELECT @DescriptiveSession = SessionId, @DescriptiveLabel = ItemLabel, @IncomingQuestions = QuestionsJson FROM (SELECT ROW_NUMBER() OVER (ORDER BY SessionId, ItemLabel) AS RowNumber, * FROM @Descriptive) AS ordered WHERE RowNumber = @DescriptiveRow;
    SET @CurrentQuestions = NULL;
    SELECT @CurrentQuestions = QuestionsJson FROM dbo.SessionDescriptiveAssignments WHERE SessionId = @DescriptiveSession AND ItemLabel = @DescriptiveLabel;
    IF @CurrentQuestions IS NULL
        INSERT INTO dbo.SessionDescriptiveAssignments (SessionId, ItemLabel, QuestionsJson, UpdatedAt) VALUES (@DescriptiveSession, @DescriptiveLabel, @IncomingQuestions, SYSUTCDATETIME());
    ELSE
    BEGIN
        SET @QuestionIndex = 0;
        SET @QuestionCount = (SELECT COUNT(*) FROM OPENJSON(@IncomingQuestions));
        SET @NextQuestionNumber = (SELECT COUNT(*) FROM OPENJSON(@CurrentQuestions)) + 1;
        WHILE @QuestionIndex < @QuestionCount
        BEGIN
            SELECT @IncomingQuestion = [value] FROM OPENJSON(@IncomingQuestions) WHERE [key] = CONVERT(NVARCHAR(10), @QuestionIndex);
            IF NOT EXISTS (SELECT 1 FROM OPENJSON(@CurrentQuestions) WHERE JSON_VALUE([value], '$.questionText') = JSON_VALUE(@IncomingQuestion, '$.questionText'))
            BEGIN
                SET @IncomingQuestion = JSON_MODIFY(@IncomingQuestion, '$.questionLabel', CONCAT('Question-', @NextQuestionNumber));
                SET @IncomingQuestion = JSON_MODIFY(@IncomingQuestion, '$.answerLabel', CONCAT('Answer-', @NextQuestionNumber));
                SET @CurrentQuestions = JSON_MODIFY(@CurrentQuestions, 'append $', JSON_QUERY(@IncomingQuestion));
                SET @NextQuestionNumber = @NextQuestionNumber + 1;
            END;
            SET @QuestionIndex = @QuestionIndex + 1;
        END;
        UPDATE dbo.SessionDescriptiveAssignments SET QuestionsJson = @CurrentQuestions, UpdatedAt = SYSUTCDATETIME() WHERE SessionId = @DescriptiveSession AND ItemLabel = @DescriptiveLabel;
    END;
    SET @DescriptiveRow = @DescriptiveRow + 1;
END;
COMMIT TRANSACTION;

SELECT SessionId, LEN(ContentHtml) AS NotesLength FROM dbo.SessionNotes WHERE SessionId IN (N'DSA-S2', N'DSA-S3');
SELECT SessionId, QuizType, COUNT(*) AS QuestionCount FROM dbo.SessionQuizQuestions WHERE SessionId IN (N'DSA-S2', N'DSA-S3') GROUP BY SessionId, QuizType ORDER BY SessionId, QuizType;
SELECT SessionId, COUNT(*) AS ProgrammingItemCount FROM dbo.SessionProgrammingExercises WHERE SessionId IN (N'DSA-S2', N'DSA-S3') GROUP BY SessionId ORDER BY SessionId;
SELECT SessionId, (SELECT COUNT(*) FROM OPENJSON(QuestionsJson)) AS DescriptiveQuestionCount FROM dbo.SessionDescriptiveAssignments WHERE SessionId IN (N'DSA-S2', N'DSA-S3') ORDER BY SessionId;
