using Microsoft.AspNetCore.Mvc;
using PhoneFarm.Core.Services.RandomInfo;

namespace PhoneFarm.Server.Controllers
{
    [ApiController]
    [Route("api/options")]
    public class OptionsController : ControllerBase
    {
        [HttpGet("countries")]
        public IActionResult GetCountries()
        {
            try
            {
                return Ok(new
                {
                    success = true,
                    data = CarrierOptionService.GetCountries()
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpGet("carriers")]
        public IActionResult GetCarriers([FromQuery] string countryCode)
        {
            try
            {
                if (string.IsNullOrEmpty(countryCode))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Thiếu countryCode"
                    });
                }

                return Ok(new
                {
                    success = true,
                    data = CarrierOptionService.GetCarriersByCountry(countryCode)
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }
    }
}