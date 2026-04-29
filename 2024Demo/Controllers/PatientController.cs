using _2024Demo.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace _2024Demo.Controllers
{
    public class PatientController : Controller
    {
        private readonly string ConnStr = "Data Source=LAPTOP-R1S64R0P\\SQLEXPRESS;Integrated Security=True;Persist Security Info=False;Pooling=False;";

        //建構子:產生畫面用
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
                var dbResult = false;
                var patientDBModel = ConvertPatientViewModeltoDBModel(patientViewModel);
                patientDBModel.Active = true;

                if (!string.IsNullOrEmpty(patientDBModel.IdNo))
                {
                    // 去資料庫找有沒有這個身分證
                    var existList = QueryPatientList(idNo: patientDBModel.IdNo).Result;

                    if (existList.Count > 0)
                    {
                        
                        if (patientDBModel.PatientId == 0 || existList[0].PatientId != patientDBModel.PatientId)
                        {
                        
                            return Json(new { Error = "建檔失敗：此身分證字號已存在資料庫中，請勿重複建檔！" });
                        }
                    }
                }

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
                    return Json(true); // 成功儲存
                }

                return Json(new { Error = "儲存失敗，請檢查資料格式或聯絡管理員。" });
            }
            catch (Exception ex)
            {
                return Json(new { Status = "Error", Error = ex.Message });
            }
        }

        //查詢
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
                }else if(dbResult.Result.Count()==0){
                    return Ok("查無資料");
                }

                    return BadRequest(dbResult);
            }
            catch (Exception ex)
            {
                return Json(new { Status = "Error", Error = ex.Message });
            }
        }

        #region SQL

        //新增病人資訊
        public Task<long> InsertPatient(PatientDBModel patient)
        {
            long insertId = 0;

            SqlConnection connection = new SqlConnection(ConnStr);

            var insertStr = @"INSERT INTO DB1.dbo.Patient
                              VALUES (@IdNo, @Active, @FamilyName, @GivenName, @Telecom, @Gender, @Birthday, @Address)
                              SELECT @InsertId =SCOPE_IDENTITY()";
            SqlCommand command = new SqlCommand(insertStr, connection);
            SqlParameter outPutValue = new SqlParameter("@InsertId", SqlDbType.BigInt);
            outPutValue.Direction = ParameterDirection.Output;

            //對應參數
            command.Parameters.Add(outPutValue);
            command.Parameters.Add(new SqlParameter("@IdNo", SqlDbType.VarChar) { Value = patient.IdNo });
            command.Parameters.Add(new SqlParameter("@Active", SqlDbType.Bit) { Value = patient.Active });
            command.Parameters.Add(new SqlParameter("@FamilyName", SqlDbType.NVarChar) { Value = patient.FamilyName });
            command.Parameters.Add(new SqlParameter("@GivenName", SqlDbType.NVarChar) { Value = patient.GivenName });
            command.Parameters.Add(new SqlParameter("@Telecom", SqlDbType.VarChar) { Value = patient.Telecom });
            command.Parameters.Add(new SqlParameter("@Gender", SqlDbType.VarChar) { Value = patient.Gender });
            command.Parameters.Add(new SqlParameter("@Birthday", SqlDbType.VarChar) { Value = patient.Birthday.ToString("yyyy/MM/dd") });
            command.Parameters.Add(new SqlParameter("@Address", SqlDbType.NVarChar) { Value = patient.Address });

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
                           FROM DB1.dbo.Patient
                           WHERE 1 = 1";
            queryStr += " AND Active = @Active";
            param.Add(new SqlParameter("@Active", SqlDbType.Bit) { Value = true });

            if (patientId != null)
            {
                queryStr += " AND PatientId = @PatientId";
                param.Add(new SqlParameter("@PatientId", SqlDbType.BigInt) { Value = patientId });
            }
            if (idNo != null)
            {
                queryStr += " AND IdNo = @IdNo";
                param.Add(new SqlParameter("@IdNo", SqlDbType.VarChar) { Value = idNo });
            }
            if (familyName != null)
            {
                queryStr += " AND FamilyName LIKE '%' +  @FamilyName + '%'";
                param.Add(new SqlParameter("@FamilyName", SqlDbType.NVarChar) { Value = familyName });
            }
            if (givenName != null)
            {
                queryStr += " AND GivenName LIKE '%' + @GivenName + '%'";
                param.Add(new SqlParameter("@GivenName", SqlDbType.NVarChar) { Value = givenName });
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
                        Address = reader.GetString(reader.GetOrdinal("Address")),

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

        public Task<bool> UpdatePatient(PatientDBModel patient)
        {
            bool result = false;
            SqlConnection connection = new SqlConnection(ConnStr);
            var insertStr = @"UPDATE DB1.dbo.Patient
                              SET IdNo = @IdNo, Active = @Active, FamilyName = @FamilyName, GivenName = @GivenName, Telecom = @Telecom, Gender = @Gender, Birthday = @Birthday, Address = @Address
                              WHERE PatientId = @PatientId";
            SqlCommand command = new SqlCommand(insertStr, connection);

            command.Parameters.Add(new SqlParameter("@PatientId", SqlDbType.BigInt) { Value = patient.PatientId });
            command.Parameters.Add(new SqlParameter("@IdNo", SqlDbType.VarChar) { Value = patient.IdNo });
            command.Parameters.Add(new SqlParameter("@Active", SqlDbType.Bit) { Value = patient.Active });
            command.Parameters.Add(new SqlParameter("@FamilyName", SqlDbType.NVarChar) { Value = patient.FamilyName });
            command.Parameters.Add(new SqlParameter("@GivenName", SqlDbType.NVarChar) { Value = patient.GivenName });
            command.Parameters.Add(new SqlParameter("@Telecom", SqlDbType.VarChar) { Value = patient.Telecom });
            command.Parameters.Add(new SqlParameter("@Gender", SqlDbType.VarChar) { Value = patient.Gender });
            command.Parameters.Add(new SqlParameter("@Birthday", SqlDbType.VarChar) { Value = patient.Birthday.ToString("yyyy/MM/dd") });
            command.Parameters.Add(new SqlParameter("@Address", SqlDbType.NVarChar) { Value = patient.Address });

            connection.Open();
            var updateResult = command.ExecuteNonQuery();
            connection.Close();

            if (updateResult > 0)
            {
                result = true;
            }

            return Task.FromResult(result);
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
    }
}
    
