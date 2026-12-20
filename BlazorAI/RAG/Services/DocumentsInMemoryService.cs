using BlazorAI.RAG.Models;

namespace BlazorAI.RAG.Services;

public class DocumentsInMemoryService
{
	public List<Document> GetDocuments() =>
	[
		new Document
		{
			Title = "Vacation Policy",
			Content = """
			Every employee is entitled to 14 business days of vacation after completing one year with the company.
			The request must be submitted at least 15 days in advance.
			The direct manager must approve the request before it takes effect.
			Vacation days cannot be split into blocks of fewer than 2 days, unless specially approved by Human Resources.
			"""
		},
		new Document
		{
			Title = "Remote Work",
			Content = """
			Employees can work remotely up to 3 days per week.
			They must attend strategic meetings in person when requested.
			The employee must ensure a stable internet connection and a suitable environment for video calls.
			Company-provided equipment is for work-related purposes only.
			"""
		},
		new Document
		{
			Title = "Equipment Request",
			Content = """
			To request a new laptop or accessory, the employee must open a ticket with the help desk.
			The ticket must include a business justification and supervisor approval.
			The estimated delivery time for equipment in stock is 3 business days.
			If the equipment is not available, Procurement will notify the estimated restocking date.
			"""
		},
		new Document
		{
			Title = "Technical Support",
			Content = """
			Technical support hours are Monday through Friday, from 8:00 a.m. to 6:00 p.m.
			Critical incidents have high priority and must be reported through the emergency channel.
			Passwords must not be shared under any circumstances.
			Password resets can be requested through the self-service portal.
			"""
		}
	];
}
