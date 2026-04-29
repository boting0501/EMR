using _2024Demo.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Data;
using System.Data.SqlClient;

namespace _2024Demo.Controllers
{
    public class PatientController : Controller
    {
        private readonly string ConnStr = "Data Source=HARRIERTWO\\SQLEXPRESS01;Integrated Security=True;Persist Security Info=False;Pooling=False;";

        public IActionResult Index()
        {
            var patientViewModel = new PatientViewModel();
            var genderCodeList = new List<SelectListItem>
            {
                new SelectListItem {Text = "男", Value = "M"},
                new SelectListItem {Text = "女", Value = "F"}
            };

            ViewBag.PatientViewModel = patientViewModel;
            ViewBag.GenderCodeList = genderCodeList;

            return View();
        }

        [HttpPost]
        public IActionResult Save([FromForm] PatientViewModel patientViewModel)
        {
            try
            {
                if (string.IsNullOrEmpty(patientViewModel.FamilyName))
                {
                    return Json(new { Error = "「姓」沒有打喔" });
                }
                else if (string.IsNullOrEmpty(patientViewModel.GivenName))
                {
                    return Json(new { Error = "「名」沒有打喔" });
                }
                else if (string.IsNullOrEmpty(patientViewModel.IdNo))
                {
                    return Json(new { Error = "「身分證」沒有打喔" });
                }
                else if (string.IsNullOrEmpty(patientViewModel.Gender))
                {
                    return Json(new { Error = "「性別」沒有選喔" });
                }
                else if (string.IsNullOrEmpty(patientViewModel.Telecom))
                {
                    return Json(new { Error = "手機號碼」沒有打喔" });
                }
                else if (string.IsNullOrEmpty(patientViewModel.Address))
                {
                    return Json(new { Error = "「地址」沒有打喔" });
                }

                var patientDBModel = ConvertPatientViewModeltoDBModel(patientViewModel);
                var dbResult = false;

                if (patientDBModel.PatientId == 0)
                {
                    dbResult = InsertPatient(patientDBModel).Result > 0;
                }
                else
                {
                    dbResult = UpdatePatient(patientDBModel).Result;
                }

                if (dbResult)
                {
                    return Ok(dbResult);
                }
                return BadRequest(dbResult);
            }
            catch (Exception ex)
            {
                return Json(new { Status = "Error", Error = ex.Message });
            }
        }

        [HttpPost]
        public IActionResult Search(long? patientId, string? idNo, string? familyName, string? givenName)
        {
            try
            {
                var resultList = new List<PatientViewModel>();
                var dbResult = QueryPatientList(patientId, idNo, familyName, givenName);

                if (dbResult.Result.Count() > 0)
                {
                    resultList = dbResult.Result.Select(ConvertPatientDBModeltoViewModel).ToList();
                    return Ok(dbResult.Result);
                }
                else if (dbResult.Result.Count() == 0)
                {
                    // 返回診斷結果視圖，並傳遞結果
                    return View("SearchResults", resultList);  // 這裡返回 SearchResults.cshtml 視圖
                }

                return BadRequest(dbResult);
            }
            catch (Exception ex)
            {
                return Json(new { Status = "Error", Error = ex.Message });
            }
        }

        [HttpPost]
        public IActionResult Delete(long patientId)
        {
            try
            {
                var patientDBModel = new PatientDBModel();
                var patientDBModelList = QueryPatientList(patientId).Result;
                if (patientDBModelList.Count() > 0)
                {
                    patientDBModel = patientDBModelList.First();
                }
                patientDBModel.Active = false;
                var dbResult = UpdatePatient(patientDBModel);
                if (dbResult.Result)
                {
                    return Ok(dbResult.Result);
                }
                return BadRequest(dbResult);
            }
            catch (Exception ex)
            {
                return Json(new { Status = "Error", Error = ex.Message });
            }
        }

        // 新增 SearchSymptoms 方法
        [HttpPost]
        public IActionResult SearchSymptoms(string symptom)
        {
            try
            {
                if (string.IsNullOrEmpty(symptom))
                {
                    return Json(new { Error = "請輸入症狀" });
                }

                // 查詢資料庫中與輸入症狀匹配的病因
                var result = QuerySymptoms(symptom);

                if (result.Count > 0)
                {
                    // 返回診斷結果視圖，並傳遞結果
                    return View("DiagnosisResults", result);  // 這裡返回 DiagnosisResults.cshtml 視圖
                }
                else
                {
                    return Json(new { Message = "未找到相關病因" });
                }
            }
            catch (Exception ex)
            {
                return Json(new { Status = "Error", Error = ex.Message });
            }
        }

        // 查詢症狀的資料庫方法
        public List<SymptomDiagnosisModel> QuerySymptoms(string symptom)
        {
            var result = new List<SymptomDiagnosisModel>();

            SqlConnection connection = new SqlConnection(ConnStr);

            // 使用等號 (=) 進行精確匹配
            var queryStr = @"SELECT Symptom, PossibleDiagnosis, Recommendations
                     FROM DB1.dbo.SymptomsTable
                     WHERE Symptom = @Symptom";

            SqlCommand command = new SqlCommand(queryStr, connection);
            command.Parameters.Add(new SqlParameter("@Symptom", symptom));

            connection.Open();
            SqlDataReader reader = command.ExecuteReader();

            if (reader.HasRows)
            {
                while (reader.Read())
                {
                    var diagnosis = new SymptomDiagnosisModel
                    {
                        Symptom = reader.GetString(reader.GetOrdinal("Symptom")),
                        PossibleDiagnosis = reader.GetString(reader.GetOrdinal("PossibleDiagnosis")),
                        Recommendations = reader.GetString(reader.GetOrdinal("Recommendations"))
                    };
                    result.Add(diagnosis);
                }
            }
            connection.Close();

            return result;
        }


        // 症狀對應病因的資料模型
        public class SymptomDiagnosisModel
        {
            public string Symptom { get; set; }
            public string PossibleDiagnosis { get; set; }
            public string Recommendations { get; set; }
        }

        #region SQL

        public Task<long> InsertPatient(PatientDBModel patient)
        {
            long insertId = 0;
            SqlConnection connection = new SqlConnection(ConnStr);
            var insertStr = @"INSERT INTO DB1.dbo.Patient
                              VALUES (@IdNo, @Active, @FamilyName, @GivenName, @Telecom, @Gender, @Birthday, @Address)
                              SELECT @InsertId = SCOPE_IDENTITY()";
            SqlCommand command = new SqlCommand(insertStr, connection);

            SqlParameter outPutValue = new SqlParameter("@InsertId", SqlDbType.BigInt);
            outPutValue.Direction = ParameterDirection.Output;

            command.Parameters.Add(outPutValue);
            command.Parameters.Add(new SqlParameter("@IdNo", patient.IdNo));
            command.Parameters.Add(new SqlParameter("@Active", patient.Active));
            command.Parameters.Add(new SqlParameter("@FamilyName", patient.FamilyName));
            command.Parameters.Add(new SqlParameter("@GivenName", patient.GivenName));
            command.Parameters.Add(new SqlParameter("@Telecom", patient.Telecom));
            command.Parameters.Add(new SqlParameter("@Gender", patient.Gender));
            command.Parameters.Add(new SqlParameter("@Birthday", patient.Birthday.ToString("yyyy-MM-dd")));
            command.Parameters.Add(new SqlParameter("@Address", patient.Address));

            connection.Open();
            command.ExecuteNonQuery();
            connection.Close();

            if (outPutValue.Value != DBNull.Value)
            {
                insertId = Convert.ToInt64(outPutValue.Value);
            }
            return Task.FromResult(insertId);
        }

        public Task<List<PatientDBModel>> QueryPatientList(long? patientId = null, string? idNo = null, string? familyName = null, string? givenName = null)
        {
            var result = new List<PatientDBModel>();

            SqlConnection connection = new SqlConnection(ConnStr);
            var param = new List<SqlParameter>();

            var queryStr = @"SELECT PatientId
                                    ,IdNo
                                    ,Active
                                    ,FamilyName
                                    ,GivenName
                                    ,Telecom
                                    ,Gender
                                    ,Birthday
                                    ,Address
                              From DB1.dbo.Patient
                              WHERE 1 = 1";

            queryStr += " AND Active = @Active";
            param.Add(new SqlParameter("@Active", true));

            if (patientId != null)
            {
                queryStr += " AND PatientId = @PatientId";
                param.Add(new SqlParameter("@PatientId", patientId));
            }
            if (idNo != null)
            {
                queryStr += " AND IdNo = @IdNo";
                param.Add(new SqlParameter("@IdNo", idNo));
            }
            if (familyName != null)
            {
                queryStr += " AND FamilyName LIKE '%' + @FamilyName + '%'";
                param.Add(new SqlParameter("@FamilyName", familyName));
            }
            if (givenName != null)
            {
                queryStr += " AND GivenName  LIKE '%' + @GivenName + '%'";
                param.Add(new SqlParameter("@GivenName", givenName));
            }
            SqlCommand command = new SqlCommand(queryStr, connection);

            foreach (var p in param)
            {
                command.Parameters.Add(p);
            }

            connection.Open();
            SqlDataReader reader = command.ExecuteReader();

            if (reader.HasRows)
            {
                while (reader.Read())
                {
                    var patient = new PatientDBModel
                    {
                        PatientId = reader.GetInt64(reader.GetOrdinal("PatientId")),
                        IdNo = reader.GetString(reader.GetOrdinal("IdNo")),
                        Active = reader.GetBoolean(reader.GetOrdinal("Active")),
                        FamilyName = reader.GetString(reader.GetOrdinal("FamilyName")),
                        GivenName = reader.GetString(reader.GetOrdinal("GivenName")),
                        Telecom = reader.GetString(reader.GetOrdinal("Telecom")),
                        Gender = reader.GetString(reader.GetOrdinal("Gender")),
                        Birthday = reader.GetDateTime(reader.GetOrdinal("Birthday")),
                        Address = reader.GetString(reader.GetOrdinal("Address"))
                    };
                    result.Add(patient);
                }
            }
            else
            {
                Console.WriteLine("查無資料");
            }
            connection.Close();
            return Task.FromResult(result);
        }

        public Task<bool> UpdatePatient(PatientDBModel patient)
        {
            bool result = false;
            SqlConnection connection = new SqlConnection(ConnStr);
            var insertStr = @"UPDATE DB1.dbo.Patient
                              SET IdNo = @IdNo, Active = @Active, FamilyName = @FamilyName, GivenName = @GivenName, Telecom = @Telecom, Gender = @Gender, Birthday = @Birthday, Address = @Address
                              WHERE PatientId = @PatientId";
            SqlCommand command = new SqlCommand(insertStr, connection);

            command.Parameters.Add(new SqlParameter("@PatientId", patient.PatientId));
            command.Parameters.Add(new SqlParameter("@IdNo", patient.IdNo));
            command.Parameters.Add(new SqlParameter("@Active", patient.Active));
            command.Parameters.Add(new SqlParameter("@FamilyName", patient.FamilyName));
            command.Parameters.Add(new SqlParameter("@GivenName", patient.GivenName));
            command.Parameters.Add(new SqlParameter("@Telecom", patient.Telecom));
            command.Parameters.Add(new SqlParameter("@Gender", patient.Gender));
            command.Parameters.Add(new SqlParameter("@Birthday", patient.Birthday.ToString("yyyy/MM/dd")));
            command.Parameters.Add(new SqlParameter("@Address", patient.Address));

            connection.Open();
            var updateResult = command.ExecuteNonQuery();
            connection.Close();

            if (updateResult > 0)
            {
                result = true;
            }

            return Task.FromResult(result);
        }
        #endregion SQL

        #region Private
        private PatientDBModel ConvertPatientViewModeltoDBModel(PatientViewModel viewModel)
        {
            return new PatientDBModel()
            {
                PatientId = viewModel.PatientId,
                IdNo = viewModel.IdNo,
                Active = viewModel.Active,
                FamilyName = viewModel.FamilyName,
                GivenName = viewModel.GivenName,
                Telecom = viewModel.Telecom,
                Gender = viewModel.Gender,
                Birthday = viewModel.Birthday,
                Address = viewModel.Address,
            };
        }

        private PatientViewModel ConvertPatientDBModeltoViewModel(PatientDBModel dbModel)
        {
            return new PatientViewModel()
            {
                PatientId = dbModel.PatientId,
                IdNo = dbModel.IdNo,
                Active = dbModel.Active,
                FamilyName = dbModel.FamilyName,
                GivenName = dbModel.GivenName,
                Telecom = dbModel.Telecom,
                Gender = dbModel.Gender,
                Birthday = dbModel.Birthday,
                Address = dbModel.Address,
            };
        }
        #endregion Private
    }
}
