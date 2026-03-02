# Static

## Getting started

--- 
To make it easy for you to get started with GitLab, here's a list of recommended next steps.

```
cd existing_repo
git remote add origin https://github.com/staticecomm-cmd/Static.ApiGateway.git
git branch -M development
git push -uf origin development
```

## Overview

---
This document outlines the build process for an API built in C# that requires connections to both a Redis instance and a database. It also details the steps necessary for the first contributor to gain access to a certain repository and configure their environment with a GitLab token.

## Prerequisites

---

### Before you start, ensure you have the following installed:

- NET SDK (v10.0)
- Redis (latest stable version)
- Docker (optional, for containerized deployment)

### Redis Setup
Ensure Redis is installed and running on your system. For development purposes, you can start Redis using the default configuration:
```bash
redis-server
```
if using Docker:
```bash
docker run --name redis -p 6379:6379 -d redis
```

## AppSettings Configuration

This project requires two essential appsettings to be configured. These settings are critical for enabling communication with the **Identity Provider** and the **Static API**. Ensure you have the correct values for these settings before running the application.

### Required AppSettings

1. **Static API AppSetting**
   - **File Path**: `src/Services/Static/src/Static.API/appsettings.json`
   - **Description**: Contains the base URL and configurations required for the Static API.

2. **Identity API AppSetting**
   - **File Path**: `src/Service/Identity/src/Static-Identity.API/appsettings.json`
   - **Description**: Contains the base URL and configurations required for the Identity Provider.

### How to Obtain the AppSettings

To get the required appsettings, please contact your team or configuration
To get the required appsettings, please contact your team or configuration manager using the following URL:  


## To Run Project
Before running the project, Select any of the launch profile below:

### Static:https
Multi-Launch all dotnet services.
### Static:https+OTel
Same as `Static:https`. Also launches OTel backends like: Grafana, Seq, Prometheus, Jaeger etc.

## Installation

---

### Install Dependencies
- Navigate to the project directory and restore the NuGet packages:
  ```bash
  dotnet restore
  ```

---

### Clearing Certificate and Update (MacOS & Linux)
- For clearing Certificate
    ```bash
    dotnet dev-certs https --clean
    dotnet dev-certs https --trust
    ```
---
### Editing this README

When you're ready to make this README your own, just edit this file and use the handy template below (or feel free to structure it however you want - this is just a starting point!). Thanks to [makeareadme.com](https://www.makeareadme.com/) for this template.

### Suggestions for a good README

Every project is different, so consider which of these sections apply to yours. The sections used in the template are suggestions for most open source projects. Also keep in mind that while a README can be too long and detailed, too long is better than too short. If you think your README is too long, consider utilizing another form of documentation rather than cutting out information.

### Name
Choose a self-explaining name for your project.

### Description
Let people know what your project can do specifically. Provide context and add a link to any reference visitors might be unfamiliar with. A list of Features or a Background subsection can also be added here. If there are alternatives to your project, this is a good place to list differentiating factors.

### Badges
On some READMEs, you may see small images that convey metadata, such as whether or not all the tests are passing for the project. You can use Shields to add some to your README. Many services also have instructions for adding a badge.

### Visuals
Depending on what you are making, it can be a good idea to include screenshots or even a video (you'll frequently see GIFs rather than actual videos). Tools like ttygif can help, but check out Asciinema for a more sophisticated method.

### Installation
Within a particular ecosystem, there may be a common way of installing things, such as using Yarn, NuGet, or Homebrew. However, consider the possibility that whoever is reading your README is a novice and would like more guidance. Listing specific steps helps remove ambiguity and gets people to using your project as quickly as possible. If it only runs in a specific context like a particular programming language version or operating system or has dependencies that have to be installed manually, also add a Requirements subsection.

### Usage
Use examples liberally, and show the expected output if you can. It's helpful to have inline the smallest example of usage that you can demonstrate, while providing links to more sophisticated examples if they are too long to reasonably include in the README.

### Support
Tell people where they can go to for help. It can be any combination of an issue tracker, a chat room, an email address, etc.

### Roadmap
If you have ideas for releases in the future, it is a good idea to list them in the README.

### Contributing
State if you are open to contributions and what your requirements are for accepting them.

For people who want to make changes to your project, it's helpful to have some documentation on how to get started. Perhaps there is a script that they should run or some environment variables that they need to set. Make these steps explicit. These instructions could also be useful to your future self.

You can also document commands to lint the code or run tests. These steps help to ensure high code quality and reduce the likelihood that the changes inadvertently break something. Having instructions for running tests is especially helpful if it requires external setup, such as starting a Selenium server for testing in a browser.

### Authors and acknowledgment
Show your appreciation to those who have contributed to the project.

### License
For open source projects, say how it is licensed.

### Project status
If you have run out of energy or time for your project, put a note at the top of the README saying that development has slowed down or stopped completely. Someone may choose to fork your project or volunteer to step in as a maintainer or owner, allowing your project to keep going. You can also make an explicit request for maintainers.

---