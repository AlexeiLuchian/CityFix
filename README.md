# CityFix

Civic issue reporting platform for Iasi. Citizens report city problems such as potholes, broken street lights or garbage, pin the exact spot on a map, follow each report's status, and push the ones that matter through comments. Built during the Centric 2026 summer practice.

## Features

- Report an issue with photos, a description, a category and an exact map location
- Browse and filter every report; sort by newest or by relevance
- Status timeline on each report: Submitted -> In Progress -> Resolved
- Comments, where relevance grows with how much a report is discussed
- Admin role: moderate reports, comments and users, and advance statuses
- Email to the reporter when the status of their report changes

## Tech Stack

- Frontend: Angular (zoneless, SSR), Leaflet maps
- Backend: ASP.NET Core (.NET 10), N-tier (WebApi / Business / Infrastructure)
- Database: SQL Server with Entity Framework Core
- Storage: Azure Blob Storage for images
- Maps and geocoding: OpenStreetMap and Nominatim
- Auth: JWT stored in httpOnly cookies

## Getting Started

### Prerequisites

- .NET 10 SDK
- Node.js 20+ and npm
- SQL Server LocalDB (ships with Visual Studio) or any SQL Server instance

### Backend

```bash
cd backend
dotnet restore
dotnet run --project SP2026.WebApi
```

The API starts on https://localhost:7294 (Swagger UI at /swagger).

### Frontend

```bash
cd frontend
npm install
npm start
```

The app runs on http://localhost:4200.

### Configuration

`backend/SP2026.WebApi/appsettings.json` ships with placeholder values. Fill in your own, ideally through `dotnet user-secrets` rather than in the file:

- `Jwt:Key` a long random signing key (32+ characters)
- `EmailSettings` SMTP host and credentials for status emails
- `AzureStorage:AccountUri` your blob storage account
- `AdminEmails` the list of emails that get admin access

### Demo Accounts

The database is seeded with demo accounts. Change them before any real deployment.

| Email | Password | Role |
| --- | --- | --- |
| admin@example.com | ChangeMeDemoAdmin1! | Admin |
| user1@example.com | ChangeMeDemoPassword1! | User |

## Running Tests

```bash
cd backend
dotnet test
```

## Project Structure

```
backend/    ASP.NET Core API (WebApi / Business / Infrastructure) plus unit and integration tests
frontend/   Angular application
```

## Team

Alexandra Urma, Alexei Luchian, Karla Ciobanu, Laurentiu Hutanu, Gabi Tancoc.

---

# API Reference

### Base URL
`https://localhost:7294/api/Reports`

## 1. Endpoints Overview (below you can find more information in examples section)

### Core Report Operations

| Method | Endpoint | Accepts (Inputs) | Returns (Outputs) |
| :--- | :--- | :--- | :--- |
| **`GET`** | `/` | **Query Params:**<br>• `category` (CategoryEnum, optional)<br>• `status` (StatusEnum, optional)<br>• `location` (string, optional)<br>• `keyword` (string, optional)<br>• `sortBy` (string, optional)<br>• `page` (int, default: 1)<br>• `pageSize` (int, default: 10) | **`200 OK`**: Paginated list of Reports |
| **`GET`** | `/{id}` | **Path Param:** `id` (Guid) | **`200 OK`**: `ReportModel`<br>**`404 Not Found`** |
| **`POST`** | `/` | **Body:** `ReportModel` (JSON) | **`201 Created`**: The created `ReportModel` |
| **`PUT`** | `/{id}` | **Path Param:** `id` (Guid)<br>**Body:** `ReportModel` (JSON) | **`204 No Content`**<br>**`404 Not Found`** |
| **`DELETE`** | `/{id}` | **Path Param:** `id` (Guid) | **`204 No Content`**<br>**`404 Not Found`** |

### Report History & Status

| Method | Endpoint | Accepts (Inputs) | Returns (Outputs) |
| :--- | :--- | :--- | :--- |
| **`GET`** | `/{id}/history` | **Path Param:** `id` (Guid) | **`200 OK`**: List of History items |
| **`POST`** | `/{id}/status` | **Path Param:** `id` (Guid)<br>**Body:** `StatusHistoryModel` (JSON) | **`204 No Content`**<br>**`404 Not Found`** |
| **`POST`** | `/{id}/duplicate` | **Path Param:** `id` (Guid) | **`204 No Content`**<br>**`404 Not Found`** |

### Comments Management

| Method | Endpoint | Accepts (Inputs) | Returns (Outputs) |
| :--- | :--- | :--- | :--- |
| **`GET`** | `/{id}/comments` | **Path Param:** `id` (Guid) | **`200 OK`**: List of Comments |
| **`POST`** | `/{id}/comments` | **Path Param:** `id` (Guid)<br>**Body:** `CommentModel` (JSON) | **`201 Created`**: The created `CommentModel`<br>**`404 Not Found`** |
| **`DELETE`**| `/{id}/comments/{commentId}`| **Path Params:**<br>• `id` (Guid)<br>• `commentId` (Guid) | **`204 No Content`**<br>**`404 Not Found`** |

### Image Management

| Method | Endpoint | Accepts (Inputs) | Returns (Outputs) |
| :--- | :--- | :--- | :--- |
| **`GET`** | `/{id}/images` | **Path Param:** `id` (Guid) | **`200 OK`**: List of Images |
| **`POST`** | `/{id}/images` | **Path Param:** `id` (Guid)<br>**Body:** Array of `ImageModel` (JSON) | **`201 Created`**: Array of created `ImageModel`s<br>**`404 Not Found`** |
| **`POST`** | `/{id}/image` | **Path Param:** `id` (Guid)<br>**Form-Data:** `file` (IFormFile, must be `image/*`) | **`201 Created`**: The uploaded Image object<br>**`400 Bad Request`**: No file or invalid content type<br>**`404 Not Found`** |
| **`DELETE`**| `/{imageId}/image` | **Path Param:** `imageId` (Guid) | **`204 No Content`**<br>**`404 Not Found`** |

---

## 2. Enumerations

APIs typically expect and return enums as either their integer values or string representations.

### `StatusEnum`
| Value | Name |
| :--- | :--- |
| **1** | Submitted |
| **2** | InProgress |
| **3** | Resolved |

### `CategoryEnum`
| Value | Name |
| :--- | :--- |
| **1** | Roads |
| **2** | Lighting |
| **3** | Sanitation |
| **4** | Parks |
| **5** | Signage |
| **6** | Water |

---

## 3. Data Models (Schemas)

*Note: Properties mapped to `DateOnly` in C# are typically serialized in JSON as ISO 8601 strings in the `YYYY-MM-DD` format.*

### `ReportModel`
The primary object representing a submitted issue.

| Property | Data Type | Notes |
| :--- | :--- | :--- |
| `id` | Guid (UUID) | Optional on creation (`null`); populated on return. |
| `title` | string | |
| `location` | string | |
| `description` | string | |
| `createdAt` | string (Date) | Format: `YYYY-MM-DD`. |
| `status` | integer / string | Corresponds to `StatusEnum`. |
| `category` | integer / string | Corresponds to `CategoryEnum`. |
| `userId` | Guid (UUID) | |
| `mainImageUrl` | string | Nullable. |
| `commentsCount` | integer | |

### `CommentModel`
Represents a user comment attached to a specific report.

| Property | Data Type | Notes |
| :--- | :--- | :--- |
| `id` | Guid (UUID) | |
| `content` | string | |
| `createdAt` | string (Date) | Format: `YYYY-MM-DD`. |
| `reportId` | Guid (UUID) | The ID of the parent report. |

### `ImageModel`
Represents an image file attached to a report.

| Property | Data Type | Notes |
| :--- | :--- | :--- |
| `id` | Guid (UUID) | |
| `blobName` | string | Defaults to an empty string if not provided. |
| `path` | string | The URL or relative path to access the image. |
| `reportId` | Guid (UUID) | The ID of the parent report. |

### `StatusHistoryModel`
Tracks when a report transitioned into a new status. 

| Property | Data Type | Notes |
| :--- | :--- | :--- |
| `id` | Guid (UUID) | |
| `status` | integer / string | Corresponds to `StatusEnum` (the new status applied). |
| `changedAt` | string (Date) | Format: `YYYY-MM-DD`. |
| `reportId` | Guid (UUID) | The ID of the parent report. |


# **Examples**

### GET /api/Reports

#### Description: Retrieve a filtered and paginated list of reports.
#### Parameters 
| Parameter | In | Type | Required | Default | Description |
| --- | --- | --- | --- | --- | --- |
| category | query | `CategoryEnum` | No | - | Filter by category |
| status | query | `StatusEnum` | No | - | Filter by status |
| location | query | string | No | - | Filter by location |
| keyword | query | string | No | - | Search in title/description |
| sortBy | query | string | No | - | Field to sort by |
| page | query | int | No | 1 | Page number |
| pageSize | query | int | No | 10 | Items per page |
#### Example Request:
```Bash
GET /api/Reports?category=1&status=1&location=Main%20St&page=1&pageSize=10
```
#### Responses
| Status | Description | Body |
| --- | --- | --- |
| 200 OK | List of reports | `[ReportModel]` |
| 400 Bad Request | Invalid parameters | Error message |
#### Example Response:
```Json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "title": "Pothole on Main Street",
    "location": "Main St & 5th Ave",
    "description": "Large pothole damaging cars",
    "createdAt": "2026-07-08",
    "status": 1,
    "category": 1,
    "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "mainImageUrl": "https://storage.blob.core.windows.net/images/abc123.jpg",
    "commentsCount": 5
  }
]
```

### GET /api/Reports/{id}

#### Description: Retrieve a single report by ID.
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | `Guid` | Yes | Report ID |
#### Example Request
```bash
GET /api/Reports/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

#### Responses
| Status | Description | Body |
| --- | --- | --- |
| 200 OK | Report details | `ReportModel` |
| 404 Not Found | Report not found | - |
#### Example Response
```JSON
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "title": "Pothole on Main Street",
  "location": "Main St & 5th Ave",
  "description": "Large pothole damaging cars",
  "createdAt": "2026-07-08",
  "status": 1,
  "category": 1,
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "mainImageUrl": "https://storage.blob.core.windows.net/images/abc123.jpg",
  "commentsCount": 5
}
```

### POST /api/Reports
#### Description: Create a new report.
#### Request Body
`ReportModel` (JSON)
#### Example Request
```BASH
POST /api/Reports
Content-Type: application/json
```
```JSON
{
  "title": "Broken Street Light",
  "location": "Elm St & 3rd Ave",
  "description": "Light not working at night",
  "createdAt": "2026-07-10",
  "status": 1,
  "category": 2,
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "commentsCount": 0
}
```
#### Responses
| Status | Description | Body | Headers |
| --- | --- | --- | --- |
| 201 Created | Report created | `ReportModel` | Location: /api/Reports/{id} |
| 400 Bad Request | Invalid data | Error message | - |
#### Example Response
```JSON
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "title": "Broken Street Light",
  "location": "Elm St & 3rd Ave",
  "description": "Light not working at night",
  "createdAt": "2026-07-10",
  "status": 1,
  "category": 2,
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "mainImageUrl": null,
  "commentsCount": 0
}
```

### GET /api/Reports/{id}/comments
#### Description: Retrieve all comments for a specific report
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | Guid | Yes | Report ID |
#### Responses
| Status | Description | Body |
| --- | --- | --- |
| 200 OK | List of comments | `[CommentModel]` |
| 404 Not Found | Report not found | - |
#### Example Response
```json
[   
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "content": "This needs urgent attention!",
    "createdAt": "2026-07-09",
    "reportId": "550e8400-e29b-41d4-a716-446655440000"
  }
]
```

### GET /api/Reports/{id}/images
#### Description: Retrieve all images for a specific report.
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | `Guid` | Yes | Report ID |

#### Responses
| Status | Description | Body |
| --- | --- | --- |
| 200 OK | List of images | [ImageModel] |
| 404 Not Found | Report not found | - |

#### Example Response
```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "blobName": "550e8400-e29b-41d4-a716-446655440000.jpg",
    "path": "https://yourstorageaccount.blob.core.windows.net/images/550e8400-e29b-41d4-a716-446655440000.jpg",
    "reportId": "550e8400-e29b-41d4-a716-446655440000"
  }
]
```


### PUT /api/Reports/{id}
#### Description: Update an existing report.
#### Request Body
Full `ReportModel` (JSON) - All fields required
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | `Guid` | Yes | Report ID |
#### Example Request
```bash
PUT /api/Reports/550e8400-e29b-41d4-a716-446655440000
Content-Type: application/json
```

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "title": "Pothole on Main Street - UPDATED",
  "location": "Main St & 5th Ave",
  "description": "Large pothole damaging cars - updated description",
  "createdAt": "2026-07-08",
  "status": 2,
  "category": 1,
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "mainImageUrl": "https://storage.blob.core.windows.net/images/abc123.jpg",
  "commentsCount": 5
}
```
#### Responses
| Status | Description | Body |
| --- | --- | --- |
| 204 No Content | Update successful | - |
| 404 Not Found | Report not found | - |

### GET /api/Reports/{id}/history
#### Description: Retrieve status history for a specific report.
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | Guid | Yes | Report ID |
#### Responses
| Status | Description | Body |
| --- | --- | --- |
| 200 OK | Status history | `[StatusHistoryModel]` |
| 404 Not Found | Report not found | - |
#### Example Response
```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "status": 1,
    "changedAt": "2026-07-08",
    "reportId": "550e8400-e29b-41d4-a716-446655440000"
  },
  {
    "id": "4fa85f64-5717-4562-b3fc-2c963f66afa6",
    "status": 2,
    "changedAt": "2026-07-09",
    "reportId": "550e8400-e29b-41d4-a716-446655440000"
  }
]
```
### DELETE /api/Reports/{id}
#### Description: Delete a report
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | Guid | Yes | Report ID |
#### Responses
| Status | Description |
| --- | --- |
| 204 No Content | Deletion successful |
| 404 Not Found | Report not found |
#### Example Request
```bash
DELETE /api/Reports/550e8400-e29b-41d4-a716-446655440000
```
### POST /api/Reports/{id}/comments
#### Description: Add a comment to a report.
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | Guid | Yes | Report ID |
#### Request Body
CommentModel (JSON)
#### Responses
| Status | Description | Body | Headers |
| --- | --- | --- | --- |
| 201 Created | Comment created | CommentModel | Location: /api/Reports/{id}/comments |
| 404 Not Found | Report not found | - | - |
#### Example Request
```bash
POST /api/Reports/550e8400-e29b-41d4-a716-446655440000/comments
Content-Type: application/json
```
```json
{
  "content": "This issue is now resolved",
  "createdAt": "2026-07-10",
  "reportId": "550e8400-e29b-41d4-a716-446655440000"
}
```
#### Example Response
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "content": "This issue is now resolved",
  "createdAt": "2026-07-10",
  "reportId": "550e8400-e29b-41d4-a716-446655440000"
}
```

### POST /api/Reports/{id}/duplicate
#### Description: Create a duplicate of a report.
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | Guid | Yes | Report ID |
#### Responses
| Status | Description |
| --- | --- |
| 204 No Content | Duplication successful |
| 404 Not Found | Report not found |
#### Example Request
```bash
POST /api/Reports/550e8400-e29b-41d4-a716-446655440000/duplicate
```
### POST /api/Reports/{id}/status
#### Description: Change the status of a report
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | `Guid` | Yes | Report ID |
#### Responses
| Status | Description |
| --- | --- |
| 204 No Content | Status changed |
| 404 Not Found | Report not found |
#### Example Request
```bash
POST /api/Reports/550e8400-e29b-41d4-a716-446655440000/status
Content-Type: application/json
```
```json
{
  "status": 2
}
```

### DELETE /api/Reports/{id}/comments/{commentId}
#### Description: Delete a comment from a report.
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | Guid | Yes | Report ID |
| commentId | path | Guid | Yes | Comment ID |
#### Responses
| Status | Description |
| --- | --- |
| 204 No Content | Deletion successful |
| 404 Not Found | Report or comment not found |
#### Example Request
```bash
DELETE /api/Reports/550e8400-e29b-41d4-a716-446655440000/comments/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

### DELETE /api/Reports/{imageId}/image
#### Description: Delete an image.
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| imageId | path | `Guid` | Yes | Image ID |
#### Responses
| Status | Description |
| --- | --- |
| 204 No Content | Deletion successful |
| 404 Not Found | Image not found |
#### Example Request
```bash
DELETE /api/Reports/3fa85f64-5717-4562-b3fc-2c963f66afa6/image
```
### POST /api/Reports/{id}/images
#### Description: Add multiple images to a report by reference.
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | `Guid` | Yes | Report ID |
#### Request Body
Array of `ImageModel` (JSON)
#### Responses
| Status | Description | Body | Headers |
| --- | --- | --- | --- |
| 201 Created | Images added | `[ImageModel]` | Location: /api/Reports/{id}/images |
| 404 Not Found | Report not found | - | - |
#### Example Request
```bash
POST /api/Reports/550e8400-e29b-41d4-a716-446655440000/images
Content-Type: application/json
```
```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "blobName": "image1.jpg",
    "path": "https://storage.blob.core.windows.net/images/image1.jpg",
    "reportId": "550e8400-e29b-41d4-a716-446655440000"
  }
]
```

#### Example Response
```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "blobName": "image1.jpg",
    "path": "https://storage.blob.core.windows.net/images/image1.jpg",
    "reportId": "550e8400-e29b-41d4-a716-446655440000"
  }
]
```


### POST /api/Reports/{id}/image
#### Description: Upload a single image file to a report.
#### Parameters
| Parameter | In | Type | Required | Description |
| --- | --- | --- | --- | --- |
| id | path | Guid | Yes | Report ID |

#### Request Body
multipart/form-data with field file (binary image data)
#### Responses
| Status | Description | Body | Headers |
| --- | --- | --- | --- |
| 201 Created | Image uploaded | `ImageModel` | Location: /api/Reports/{id}/images |
| 400 Bad Request | No file or invalid type | Error message | - |
| 404 Not Found | Report not found | - | - |
#### Example Request
```bash
POST /api/Reports/550e8400-e29b-41d4-a716-446655440000/image
Content-Type: multipart/form-data; boundary=----WebKitFormBoundary7MA4YWxkTrZu0gW

------WebKitFormBoundary7MA4YWxkTrZu0gW
Content-Disposition: form-data; name="file"; filename="pothole.jpg"
Content-Type: image/jpeg

[binary image data]
------WebKitFormBoundary7MA4YWxkTrZu0gW--
```
#### Example Response
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "blobName": "550e8400-e29b-41d4-a716-446655440000.jpg",
  "path": "https://yourstorageaccount.blob.core.windows.net/images/550e8400-e29b-41d4-a716-446655440000.jpg",
  "reportId": "550e8400-e29b-41d4-a716-446655440000"
}
```
