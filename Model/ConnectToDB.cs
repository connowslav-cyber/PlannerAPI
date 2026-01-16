using Microsoft.Extensions.Configuration;
using Npgsql;
using PlannerAPI.Model;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;

public class ConnectToDb
{
    private readonly string connectionString = "Server=localhost;Port=5432;Database=Planner;User Id=postgres;Password=1;";

    public static int progress {get; set;} 

    public static int asincerrors {get; set;}     

    public static long totalCount {get; set;}     

    public static long curperm {get; set;}     

    public static bool stop {get; set;}     

    public static int idle_dur_best {get; set;} 

    public static int tasksqty_best {get; set;}   

    public static object lockObject {get; set;}
    public static bool isWriting {get; set;}      


    public ConnectToDb()
    {

        var builder = new ConfigurationBuilder().SetBasePath(Directory.GetCurrentDirectory()).AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);

        var configuration = builder.Build();

        connectionString = configuration.GetConnectionString("DefaultConnection");

    }

    public bool ValidateUser(string login, string password)
    {
        try
        {
            using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
            {
                connection.Open();

                string query = "SELECT COUNT(*) FROM users WHERE login = @login AND password = @password";

                using (NpgsqlCommand command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@login", login);
                    command.Parameters.AddWithValue("@password", password);

                    int count = Convert.ToInt32(command.ExecuteScalar());

                    return count > 0;
                }
            }
        }
        catch (Exception ex)
        {
            // Логирование ошибки
            Console.WriteLine($"Ошибка при проверке пользователя: {ex.Message}");
            return false;
        }
    }

    public users GetUserByLogin(string login)
    {
        try
        {
            using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
            {
                connection.Open();

                string query = "SELECT guid, login, password FROM users WHERE login = @login";

                using (NpgsqlCommand command = new NpgsqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@login", login);

                    using (NpgsqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new users
                            {
                                guid = reader.GetGuid(0),
                                login = reader.GetString(1),
                                password = reader.GetString(2)
                            };
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при получении пользователя: {ex.Message}");
        }

        return null;
    }



        public List<resource> GetResources()
    {
        List<resource> resources = new List<resource>();

        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand("SELECT res.*, sh.latitude, sh.longitude FROM resource res LEFT JOIN shift sh on sh.resource_id = res.uid", connection))
            {
                using (NpgsqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var res = new resource();
                        res.uid = (Guid)reader["uid"];
                        res.name = (string)reader["name"];
                        res.time_ins = (DateTime)reader["time_ins"];
                        res.company_id = (Guid)reader["company_id"];
                        if (reader["latitude"] == DBNull.Value) res.latitude = 0;
                        else res.latitude = (double)reader["latitude"];
                        if (reader["longitude"] == DBNull.Value) res.longitude = 0;
                        else res.longitude = (double)reader["longitude"];
                        resources.Add(res);
                    }
                }
            }
        }

        return resources;
    }

    public bool PutResource(resource res)
    {
        int rowsAffected=0;
        
        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            string sql = "INSERT INTO resource (uid, name, time_ins, company_id) VALUES (@uid, @name, @time_ins, @company_id)";          
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("uid", res.uid);
                command.Parameters.AddWithValue("name", res.name);
                command.Parameters.AddWithValue("time_ins", res.time_ins);
                command.Parameters.AddWithValue("company_id", res.company_id);                
                rowsAffected = command.ExecuteNonQuery();
            }
        }
        if (rowsAffected>0) return true; else return false;

    }    

    public bool ClearResources()
    {
        int rowsAffected=0;
        
        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            string sql = "DELETE FROM resource";          
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
            {
          
                rowsAffected = command.ExecuteNonQuery();
            }
        }
        if (rowsAffected>0) return true; else return false;

    }   


   public List<task> GetTasks()
    {
        List<task> tasks = new List<task>();

        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand("SELECT * FROM task order by time_pref_start", connection))
            {
                using (NpgsqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var tsk = new task();
                        tsk.uid = (Guid)reader["uid"];
                        tsk.name = (string)reader["name"];
                        tsk.time_ins = (DateTime)reader["time_ins"];
                        tsk.company_id = (Guid)reader["company_id"];
                        tsk.time_pref_start = (DateTime)reader["time_pref_start"];
                        tsk.time_pref_finish = (DateTime)reader["time_pref_finish"];
                        tsk.duration = (int)reader["duration"]; 
                        tasks.Add(tsk);
                    }
                }
            }
        }

        return tasks;
    }

    public bool PutTask(task task)
    {
        int rowsAffected=0;
        
        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            string sql = "INSERT INTO task (uid, name, time_ins, time_pref_start, time_pref_finish, duration, company_id) VALUES (@uid, @name, @time_ins, @time_pref_start, @time_pref_finish, @duration, @company_id)";          
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("uid", task.uid);
                command.Parameters.AddWithValue("name", task.name);
                command.Parameters.AddWithValue("time_ins", task.time_ins);
                command.Parameters.AddWithValue("time_pref_start", task.time_pref_start);
                command.Parameters.AddWithValue("time_pref_finish", task.time_pref_finish);      
                command.Parameters.AddWithValue("duration", task.duration);                                             
                command.Parameters.AddWithValue("company_id", task.company_id);                
                rowsAffected = command.ExecuteNonQuery();
            }
        }
        if (rowsAffected>0) return true; else return false;

    }   

    public bool ClearTasks()
    {
        int rowsAffected=0;
        
        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            string sql = "DELETE FROM task";          
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
            {
          
                rowsAffected = command.ExecuteNonQuery();
            }
        }
        if (rowsAffected>0) return true; else return false;

    }      

   public List<shift> GetShifts()
    {
        List<shift> shifts = new List<shift>();

        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand("SELECT * FROM shift order by time_start", connection))
            {
                using (NpgsqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var shift = new shift();
                        shift.uid = (Guid)reader["uid"];
                        shift.name = (string)reader["name"];
                        shift.owner = (string)reader["owner"];
                        shift.time_ins = (DateTime)reader["time_ins"];
                        shift.resource_id = (Guid)reader["resource_id"];
                        shift.time_start = (DateTime)reader["time_start"];
                        shift.time_finish = (DateTime)reader["time_finish"];
                        shifts.Add(shift);
                    }
                }
            }
        }

        return shifts;
    }   

    public bool PutShift(shift shift)
    {
        int rowsAffected=0;
        
        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            string sql = "INSERT INTO shift (uid, name, time_ins, resource_id, time_start, time_finish) VALUES (@uid, @name, @time_ins, @resource_id, @time_start, @time_finish)";          
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("uid", shift.uid);
                command.Parameters.AddWithValue("name", shift.name);
                command.Parameters.AddWithValue("time_ins", shift.time_ins);
                command.Parameters.AddWithValue("resource_id", shift.resource_id);
                command.Parameters.AddWithValue("time_start", shift.time_start);      
                command.Parameters.AddWithValue("time_finish", shift.time_finish);                                             
                rowsAffected = command.ExecuteNonQuery();
            }
        }
        if (rowsAffected>0) return true; else return false;

    }   

    public bool ClearShifts()
    {
        int rowsAffected=0;
        
        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            string sql = "DELETE FROM shift";          
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
            {
          
                rowsAffected = command.ExecuteNonQuery();
            }
        }
        if (rowsAffected>0) return true; else return false;

    }   

   public List<shift_task> GetShiftTasks()
   {
        List<shift_task> shift_tasks = new List<shift_task>();

        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand("SELECT shta.shift_id, sh.name shift_name, shta.task_id, ta.name task_name, shta.time_ins, shta.time_sched_start, shta.time_sched_finish, shta.idle_dur FROM shift_task shta left join shift sh on sh.uid=shta.shift_id left join task ta on ta.uid=shta.task_id where shta.islast", connection))
            {
                using (NpgsqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var tsk = new shift_task();
                        tsk.shift_id = (Guid)reader["shift_id"];
                        tsk.shift_name = (string)reader["shift_name"];
                        tsk.task_id = (Guid)reader["task_id"];  
                        tsk.task_name = (string)reader["task_name"];                                              
                        tsk.time_ins = (DateTime)reader["time_ins"];
                        tsk.time_sched_start = (DateTime)reader["time_sched_start"]; 
                        tsk.time_sched_finish = (DateTime)reader["time_sched_finish"];  
                        tsk.idle_dur =  (int)reader["idle_dur"];
                        shift_tasks.Add(tsk);
                    }
                }
            }
        }

        return shift_tasks;
    }    

    public bool PutShiftTask(shift_task shift_task)
    {
        int rowsAffected=0;
        
        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            string sql = "Update shift_task set islast=false where shift_id=@shift_id and task_id=@task_id and islast; INSERT INTO shift_task (shift_id, task_id, islast, time_ins, time_sched_start, time_sched_finish, idle_dur) VALUES (@shift_id, @task_id, true, @time_ins, @time_sched_start, @time_sched_finish, @idle_dur)";          
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("shift_id", shift_task.shift_id);
                command.Parameters.AddWithValue("task_id", shift_task.task_id);
                command.Parameters.AddWithValue("time_ins", shift_task.time_ins);
                command.Parameters.AddWithValue("time_sched_start", shift_task.time_sched_start.GetValueOrDefault());
                command.Parameters.AddWithValue("time_sched_finish", shift_task.time_sched_finish.GetValueOrDefault());  
                command.Parameters.AddWithValue("idle_dur", shift_task.idle_dur);                     
                                          
                rowsAffected = command.ExecuteNonQuery();
            }
        }
        if (rowsAffected>0) return true; else return false;

    }      

    public bool ClearShiftTasks()
    {
        int rowsAffected=0;
        
        using (NpgsqlConnection connection = new NpgsqlConnection(connectionString))
        {
            string sql = "DELETE FROM shift_task";          
            connection.Open();

            using (NpgsqlCommand command = new NpgsqlCommand(sql, connection))
            {
          
                rowsAffected = command.ExecuteNonQuery();
            }
        }
        if (rowsAffected>0) return true; else return false;

    }   

    static IEnumerable<IEnumerable<T>> GetPermutations<T>(IEnumerable<T> list)
    {
        if (list.Count() == 1)
        {
            yield return list;
        }
        else
        {
            foreach (var item in list)
            {
                var remainingList = list.Where(i => !i.Equals(item));
                foreach (var permutation in GetPermutations(remainingList))
                {
                    yield return new[] { item }.Concat(permutation);
                }
            }
        }
    }

    public static long CalculateFactorial(int n)
    {
        if (n < 0)
            throw new ArgumentException("Factorial is not defined for negative numbers.");

        long factorial = 1;
        for (int i = 2; i <= n; i++)
        {
            factorial *= i;
        }

        return factorial;
    }    

    public void Process(IEnumerable<IEnumerable<task>> tasksperm, IEnumerable<shift> shifts)
    {
        foreach (var tasks in tasksperm)
        {
            if (stop) break;// передали сигнал остановки выходим

            progress=(int)(curperm++*100/totalCount);              

            var shift_tasks=new List<shift_task>();
            var time_ins=DateTime.UtcNow; //у всех объектов будет одинаковый тайм инс                
            var idle_dur_current=0;
            var tasksqty_current=0;  
                
            var shift_task = new shift_task(); 
 
            foreach (var task in tasks) {

                shift_task=FindShiftForTask(shifts, task);
                if (shift_task!=null){
                    shift_task.time_ins=time_ins;
                    shift_tasks.Add(shift_task);
                    idle_dur_current=idle_dur_current+shift_task.idle_dur;
                    tasksqty_current++;
                }
                
                //if (idle_dur_best>0 && (idle_dur_current>idle_dur_best && tasksqty_current<=tasksqty_best )) break; //нет смысла продолжать если уже превышен прошлый результат
            }

            if (tasksqty_current>tasksqty_best || (tasksqty_current==tasksqty_best && idle_dur_current<idle_dur_best)) {
                //запишем результат в бд
                ClearShiftTasks();
                foreach (var st in shift_tasks) PutShiftTask(st);  
                idle_dur_best=idle_dur_current;
                tasksqty_best=tasksqty_current;
            }
        }
    }    



    public void ProcessPartition(IEnumerable<task>[] taskspermar, IEnumerable<shift> shifts, long start, long end)
    {

        for (long i = start; i < end; i++)
        {
            if (stop) break;// передали сигнал остановки выходим

            if (i >= totalCount) break;
      

            var shift_tasks=new List<shift_task>();
            var time_ins=DateTime.UtcNow; //у всех объектов будет одинаковый тайм инс                
            var idle_dur_current=0;
            var tasksqty_current=0;  
                
            var shift_task = new shift_task(); 
 
            foreach (var task in taskspermar[i]) {

                shift_task=FindShiftForTask(shifts, task);
                if (shift_task!=null){
                    shift_task.time_ins=time_ins;
                    shift_tasks.Add(shift_task);
                    idle_dur_current=idle_dur_current+shift_task.idle_dur;
                    tasksqty_current++;
                }
                
                //if (idle_dur_best>0 && (idle_dur_current>idle_dur_best && tasksqty_current<=tasksqty_best )) break; //нет смысла продолжать если уже превышен прошлый результат
            }

            lock (lockObject)
            {
                if (tasksqty_current>tasksqty_best || (tasksqty_current==tasksqty_best && idle_dur_current<idle_dur_best)) {
                    //запишем результат в бд
                    while (isWriting) Monitor.Wait(lockObject);   
                    isWriting = true;             
                    ClearShiftTasks();
                    foreach (var st in shift_tasks) PutShiftTask(st);  
                    idle_dur_best=idle_dur_current;
                    tasksqty_best=tasksqty_current;
                    isWriting = false;
                    Monitor.PulseAll(lockObject);
                }
            }

        }

    }    

    public shift_task? FindShiftForTask(IEnumerable<shift> shifts, task task)
    {
        var shift_task = (shift_task?)null; 
        var shift_time_free= new List<shift>();    
        shift_time_free.AddRange(shifts);  
        var cur_shift=new shift(); 
        var work_start=(DateTime?)null;         
        foreach (var shift in shifts){
            cur_shift=shift_time_free.First(x => x.uid == shift.uid);
            if (cur_shift.time_free==null) cur_shift.time_free=shift.time_start;
            //проверяем либо время начала заказа между смены либо время конца заказа
            if ((shift.time_start<=task.time_pref_start && task.time_pref_start<=shift.time_finish) || (shift.time_start<=task.time_pref_finish && task.time_pref_finish<=shift.time_finish) ) {
                //здесь та же проверка только с временем свободы смены которая постепенно меняется
                if((cur_shift.time_free<=task.time_pref_start && task.time_pref_start<=shift.time_finish) || (cur_shift.time_free<=task.time_pref_finish && task.time_pref_finish<=shift.time_finish) ){
                    //начинаем работу с момента освобождения смены но если окно заказа начинается позже тогда стартуем с окна заказа(получаем простой)
                    work_start = cur_shift.time_free;//shift.time_free;
                    if (task.time_pref_start>=cur_shift.time_free) work_start=task.time_pref_start;
                        
                    //если расч время начала работы плюс дюрейшн не уходит за окно заказа и смены тогда планируем
                    if((work_start+TimeSpan.FromSeconds(task.duration)<=task.time_pref_finish) && (work_start+TimeSpan.FromSeconds(task.duration)<=shift.time_finish)){
                        shift_task=new shift_task();
                        // shift_task.time_ins=time_ins;                        
                        shift_task.shift_id=shift.uid;
                        shift_task.task_id=task.uid;

                        shift_task.time_sched_start=work_start;
                        shift_task.time_sched_finish=work_start+TimeSpan.FromSeconds(task.duration);
                        //запоминаем сколько было секунд простоя наш главный параметр оптимизации

                        shift_task.idle_dur=(int)((work_start.Value-cur_shift.time_free.Value).TotalSeconds);  
                        
                        if(shift_task.idle_dur<0) {
                            asincerrors++;
                            break; //проверка на валидность работы многопоточности 
                        }

                        //смещаем время свободы смены после выполнения заказа                                                            
                        cur_shift.time_free=work_start+TimeSpan.FromSeconds(task.duration);

                        break;//разместили таск выходим из цикла по шифтам идем к следующему таску

                    }
                }
            }
        }
        return shift_task;
    }




    public async Task StartScheduler(bool sinc)
    {
        await Task.Run(() =>
        {
            progress=0;
            stop=false;
            asincerrors=0;
            var tasks=GetTasks();
            var shifts=GetShifts();


            var tasksperm = GetPermutations(tasks);
            var taskpermar = new IEnumerable<task>[0];

            if (!sinc) taskpermar=tasksperm.ToArray();


            var shiftsperm = new List<List<shift>>();//GetPermutations(shifts); 

            shiftsperm.Add(shifts);//сначала по дате начала смены
            shiftsperm.Add(shifts.OrderBy(obj => obj.time_finish).ToList());//потом по дате конца
            shiftsperm.Add(shifts.OrderBy(obj => (obj.time_finish-obj.time_start)).ToList());//потом самые короткие вначале
            shiftsperm.Add(shifts.OrderByDescending(obj => (obj.time_finish-obj.time_start)).ToList());//потом самые длинные вначале            


            //long permqty=shiftsperm.Count();//CalculateFactorial(shifts.Count);
            totalCount=CalculateFactorial(tasks.Count);
            if (sinc) totalCount=totalCount*shiftsperm.Count;

            int partitionCount = 8;
            long partitionSize = totalCount / partitionCount; // Calculate the size of each partition

            long startIndex = 0;
            long endIndex = partitionSize;

            long startIndex1 = endIndex;
            long endIndex1 = endIndex + partitionSize;

            long startIndex2 = endIndex1;
            long endIndex2 = endIndex1 + partitionSize;      

            long startIndex3 = endIndex2;
            long endIndex3 = endIndex2 + partitionSize;         

            long startIndex4 = endIndex3;
            long endIndex4 = endIndex3 + partitionSize;      

            long startIndex5 = endIndex4;
            long endIndex5 = endIndex4 + partitionSize;                                   

            long startIndex6 = endIndex5;
            long endIndex6 = endIndex5 + partitionSize;                                   

            long startIndex7 = endIndex6;
            long endIndex7 = totalCount;                                   

            idle_dur_best=0;
            tasksqty_best=0;     

            lockObject = new object();
            isWriting = false;

            curperm=1;

            //Parallel.ForEach(shiftsperm, (shift1, loopState) =>{
            foreach (var shifts1 in shiftsperm) {

                if (stop) break;

                //curperm=curperm++;
                
                if (sinc) Process(tasksperm, shifts1);
                else
                {// Process each partition in parallel using Parallel.Invoke
                    Parallel.Invoke(
                        () => ProcessPartition(taskpermar, shifts1, startIndex, endIndex),
                        () => ProcessPartition(taskpermar, shifts1, startIndex1, endIndex1),
                        () => ProcessPartition(taskpermar, shifts1, startIndex2, endIndex2),       
                        () => ProcessPartition(taskpermar, shifts1, startIndex3, endIndex3),
                        () => ProcessPartition(taskpermar, shifts1, startIndex4, endIndex4),
                        () => ProcessPartition(taskpermar, shifts1, startIndex5, endIndex5),
                        () => ProcessPartition(taskpermar, shifts1, startIndex6, endIndex6),
                        () => ProcessPartition(taskpermar, shifts1, startIndex7, totalCount)                                                                                                                        
                    );           
                }     
                if (!sinc) progress=(int)(curperm++*100/shiftsperm.Count());  //для несинхрона прогрес можно считать только по шифтам

            }//);

        });
    }


}
