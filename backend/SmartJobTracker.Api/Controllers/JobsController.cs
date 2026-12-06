using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartJobTracker.Api.Data;
using SmartJobTracker.Api.Models;

namespace SmartJobTracker.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class JobsController : ControllerBase
    {
        private readonly SmartJobTrackerDbContext _context;
        private readonly ILogger<JobsController> _logger;

        public JobsController(SmartJobTrackerDbContext context, ILogger<JobsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/Jobs
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Job>>> GetJobs(
            [FromQuery] JobStatus? status = null,
            [FromQuery] JobPriority? priority = null,
            [FromQuery] JobCategory? category = null,
            [FromQuery] int? assignedToUserId = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            try
            {
                var query = _context.Jobs
                    .Include(j => j.AssignedToUser)
                    .Include(j => j.Subtasks)
                    .Include(j => j.Comments!)
                        .ThenInclude(c => c.Author)
                    .Include(j => j.Attachments)
                    .AsQueryable();

                // Apply filters
                if (status.HasValue)
                    query = query.Where(j => j.Status == status.Value);

                if (priority.HasValue)
                    query = query.Where(j => j.Priority == priority.Value);

                if (category.HasValue)
                    query = query.Where(j => j.Category == category.Value);

                if (assignedToUserId.HasValue)
                    query = query.Where(j => j.AssignedToUserId == assignedToUserId.Value);

                // Apply pagination
                var totalCount = await query.CountAsync();
                var jobs = await query
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .OrderByDescending(j => j.CreatedAt)
                    .ToListAsync();

                Response.Headers["X-Total-Count"] = totalCount.ToString();
                Response.Headers["X-Page"] = page.ToString();
                Response.Headers["X-Page-Size"] = pageSize.ToString();

                return Ok(jobs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving jobs");
                return StatusCode(500, "An error occurred while retrieving jobs");
            }
        }

        // GET: api/Jobs/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Job>> GetJob(int id)
        {
            try
            {
                var job = await _context.Jobs
                    .Include(j => j.AssignedToUser)
                    .Include(j => j.Subtasks)
                    .Include(j => j.Comments!)
                        .ThenInclude(c => c.Author)
                    .Include(j => j.Attachments)
                    .FirstOrDefaultAsync(j => j.Id == id);

                if (job == null)
                {
                    return NotFound($"Job with ID {id} not found");
                }

                // Sort subtasks and comments after loading
                if (job.Subtasks != null)
                {
                    job.Subtasks = job.Subtasks.OrderBy(s => s.SortOrder).ToList();
                }

                if (job.Comments != null)
                {
                    job.Comments = job.Comments.OrderByDescending(c => c.CreatedAt).ToList();
                }

                return Ok(job);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving job with ID {JobId}", id);
                return StatusCode(500, "An error occurred while retrieving the job");
            }
        }

        // POST: api/Jobs
        [HttpPost]
        public async Task<ActionResult<Job>> CreateJob(Job job)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Validate assigned user exists if provided
                if (job.AssignedToUserId.HasValue)
                {
                    var userExists = await _context.Users.AnyAsync(u => u.Id == job.AssignedToUserId.Value);
                    if (!userExists)
                    {
                        return BadRequest($"User with ID {job.AssignedToUserId.Value} does not exist");
                    }
                }

                // Set creation timestamp
                job.CreatedAt = DateTime.UtcNow;
                job.UpdatedAt = DateTime.UtcNow;

                _context.Jobs.Add(job);
                await _context.SaveChangesAsync();

                // Reload the job with navigation properties
                var createdJob = await _context.Jobs
                    .Include(j => j.AssignedToUser)
                    .FirstOrDefaultAsync(j => j.Id == job.Id);

                return CreatedAtAction(nameof(GetJob), new { id = job.Id }, createdJob);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating job");
                return StatusCode(500, "An error occurred while creating the job");
            }
        }

        // PUT: api/Jobs/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateJob(int id, Job job)
        {
            try
            {
                if (id != job.Id)
                {
                    return BadRequest("Job ID mismatch");
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var existingJob = await _context.Jobs.FindAsync(id);
                if (existingJob == null)
                {
                    return NotFound($"Job with ID {id} not found");
                }

                // Validate assigned user exists if provided
                if (job.AssignedToUserId.HasValue)
                {
                    var userExists = await _context.Users.AnyAsync(u => u.Id == job.AssignedToUserId.Value);
                    if (!userExists)
                    {
                        return BadRequest($"User with ID {job.AssignedToUserId.Value} does not exist");
                    }
                }

                // Update properties
                existingJob.Title = job.Title;
                existingJob.Description = job.Description;
                existingJob.Status = job.Status;
                existingJob.Priority = job.Priority;
                existingJob.Category = job.Category;
                existingJob.AssignedToUserId = job.AssignedToUserId;
                existingJob.DueDate = job.DueDate;
                existingJob.StartDate = job.StartDate;
                existingJob.CompletedDate = job.CompletedDate;
                existingJob.ProgressPercentage = job.ProgressPercentage;
                existingJob.EstimatedHours = job.EstimatedHours;
                existingJob.ActualHours = job.ActualHours;
                existingJob.Notes = job.Notes;
                existingJob.Tags = job.Tags;
                existingJob.IsRecurring = job.IsRecurring;
                existingJob.RecurrencePattern = job.RecurrencePattern;
                existingJob.UpdatedAt = DateTime.UtcNow;

                // Auto-set completion date when status changes to Completed
                if (job.Status == JobStatus.Completed && existingJob.CompletedDate == null)
                {
                    existingJob.CompletedDate = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();

                return NoContent();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!JobExists(id))
                {
                    return NotFound();
                }
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating job with ID {JobId}", id);
                return StatusCode(500, "An error occurred while updating the job");
            }
        }

        // PATCH: api/Jobs/5/status
        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateJobStatus(int id, [FromBody] JobStatus status)
        {
            try
            {
                var job = await _context.Jobs.FindAsync(id);
                if (job == null)
                {
                    return NotFound($"Job with ID {id} not found");
                }

                job.Status = status;
                job.UpdatedAt = DateTime.UtcNow;

                // Auto-set completion date when status changes to Completed
                if (status == JobStatus.Completed && job.CompletedDate == null)
                {
                    job.CompletedDate = DateTime.UtcNow;
                    job.ProgressPercentage = 100;
                }

                await _context.SaveChangesAsync();

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating job status for ID {JobId}", id);
                return StatusCode(500, "An error occurred while updating job status");
            }
        }

        // PATCH: api/Jobs/5/progress
        [HttpPatch("{id}/progress")]
        public async Task<IActionResult> UpdateJobProgress(int id, [FromBody] int progressPercentage)
        {
            try
            {
                if (progressPercentage < 0 || progressPercentage > 100)
                {
                    return BadRequest("Progress percentage must be between 0 and 100");
                }

                var job = await _context.Jobs.FindAsync(id);
                if (job == null)
                {
                    return NotFound($"Job with ID {id} not found");
                }

                job.ProgressPercentage = progressPercentage;
                job.UpdatedAt = DateTime.UtcNow;

                // Auto-update status based on progress
                if (progressPercentage == 100 && job.Status != JobStatus.Completed)
                {
                    job.Status = JobStatus.Completed;
                    job.CompletedDate = DateTime.UtcNow;
                }
                else if (progressPercentage > 0 && job.Status == JobStatus.Todo)
                {
                    job.Status = JobStatus.InProgress;
                    job.StartDate ??= DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating job progress for ID {JobId}", id);
                return StatusCode(500, "An error occurred while updating job progress");
            }
        }

        // DELETE: api/Jobs/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteJob(int id)
        {
            try
            {
                var job = await _context.Jobs.FindAsync(id);
                if (job == null)
                {
                    return NotFound($"Job with ID {id} not found");
                }

                _context.Jobs.Remove(job);
                await _context.SaveChangesAsync();

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting job with ID {JobId}", id);
                return StatusCode(500, "An error occurred while deleting the job");
            }
        }

        // GET: api/Jobs/user/5
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<Job>>> GetJobsByUser(int userId)
        {
            try
            {
                var userExists = await _context.Users.AnyAsync(u => u.Id == userId);
                if (!userExists)
                {
                    return NotFound($"User with ID {userId} not found");
                }

                var jobs = await _context.Jobs
                    .Include(j => j.AssignedToUser)
                    .Include(j => j.Subtasks)
                    .Where(j => j.AssignedToUserId == userId)
                    .OrderByDescending(j => j.CreatedAt)
                    .ToListAsync();

                return Ok(jobs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving jobs for user {UserId}", userId);
                return StatusCode(500, "An error occurred while retrieving user jobs");
            }
        }

        // GET: api/Jobs/statistics
        [HttpGet("statistics")]
        public async Task<ActionResult<object>> GetJobStatistics()
        {
            try
            {
                var stats = new
                {
                    TotalJobs = await _context.Jobs.CountAsync(),
                    CompletedJobs = await _context.Jobs.CountAsync(j => j.Status == JobStatus.Completed),
                    InProgressJobs = await _context.Jobs.CountAsync(j => j.Status == JobStatus.InProgress),
                    TodoJobs = await _context.Jobs.CountAsync(j => j.Status == JobStatus.Todo),
                    OverdueJobs = await _context.Jobs.CountAsync(j => j.DueDate < DateTime.UtcNow && j.Status != JobStatus.Completed),
                    HighPriorityJobs = await _context.Jobs.CountAsync(j => j.Priority == JobPriority.High || j.Priority == JobPriority.Critical),
                    JobsByCategory = await _context.Jobs
                        .GroupBy(j => j.Category)
                        .Select(g => new { Category = g.Key, Count = g.Count() })
                        .ToListAsync()
                };

                return Ok(stats);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving job statistics");
                return StatusCode(500, "An error occurred while retrieving job statistics");
            }
        }

        private bool JobExists(int id)
        {
            return _context.Jobs.Any(e => e.Id == id);
        }
    }
}