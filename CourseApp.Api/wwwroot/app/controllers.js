angular.module('courseApp')
    .controller('NavController', ['$location', 'authService', function ($location, authService) {
        var nav = this;
        nav.auth = authService;
        nav.logout = function () {
            authService.logout();
            $location.path('/login');
        };
    }])

    .controller('LoginController', ['$location', 'authService', 'errorMessage', function ($location, authService, errorMessage) {
        var vm = this;
        vm.credentials = {};

        vm.login = function () {
            vm.error = '';
            return authService.login(vm.credentials).then(function () {
                $location.path('/dashboard');
            }, function (response) {
                vm.error = errorMessage(response, 'Login failed.');
            });
        };
    }])

    .controller('RegisterController', ['$filter', 'authService', 'errorMessage', function ($filter, authService, errorMessage) {
        var vm = this;
        vm.user = { designation: 'Student' };

        vm.register = function () {
            vm.error = '';
            vm.success = '';
            // Send the calendar date as typed, so the time zone cannot shift it by a day.
            var details = angular.extend({}, vm.user, {
                dateOfBirth: $filter('date')(vm.user.dateOfBirth, 'yyyy-MM-dd')
            });
            return authService.register(details).then(function () {
                vm.success = 'Account created. You can now log in.';
            }, function (response) {
                vm.error = errorMessage(response, 'Registration failed.');
            });
        };
    }])

    .controller('CourseController', ['$window', 'authService', 'courseService', 'errorMessage',
        function ($window, authService, courseService, errorMessage) {
            var vm = this;
            vm.courses = [];
            vm.form = {};
            vm.editingId = null;
            vm.canManage = authService.canManageCourses();
            // Teachers get the class register only for their own courses.
            vm.canTeach = function (course) {
                return authService.isAdmin() ||
                    (authService.getRole() === 'Teacher' && course.teacherName === authService.getName());
            };

            vm.load = function () {
                return courseService.getAll().then(function (response) {
                    vm.courses = response.data;
                }, function (response) {
                    vm.error = errorMessage(response, 'Could not load courses.');
                });
            };

            vm.save = function () {
                vm.error = '';
                var request = vm.editingId
                    ? courseService.update(vm.editingId, vm.form)
                    : courseService.create(vm.form);

                return request.then(function () {
                    vm.cancel();
                    return vm.load();
                }, function (response) {
                    vm.error = errorMessage(response, 'Could not save the course.');
                });
            };

            vm.edit = function (course) {
                vm.error = '';
                vm.editingId = course.courseId;
                vm.form = {
                    courseCode: course.courseCode,
                    title: course.title,
                    description: course.description,
                    credits: course.credits
                };
            };

            vm.cancel = function () {
                vm.editingId = null;
                vm.form = {};
            };

            vm.remove = function (course) {
                if (!$window.confirm('Delete ' + course.courseCode + '?')) { return; }
                vm.error = '';
                return courseService.remove(course.courseId).then(function () {
                    if (vm.editingId === course.courseId) { vm.cancel(); }
                    return vm.load();
                }, function (response) {
                    vm.error = errorMessage(response, 'Could not delete the course.');
                });
            };

            vm.load();
        }])

    .controller('UserController', ['$window', '$filter', 'userService', 'errorMessage',
        function ($window, $filter, userService, errorMessage) {
            var vm = this;
            vm.users = [];
            vm.editingId = null;
            vm.form = { designation: 'Student' };

            vm.load = function () {
                return userService.getAll().then(function (response) {
                    vm.users = response.data;
                }, function (response) {
                    vm.error = errorMessage(response, 'Could not load users.');
                });
            };

            vm.save = function () {
                vm.error = '';
                var details = angular.extend({}, vm.form, {
                    dateOfBirth: $filter('date')(vm.form.dateOfBirth, 'yyyy-MM-dd')
                });
                var request = vm.editingId
                    ? userService.update(vm.editingId, details)
                    : userService.create(details);

                return request.then(function () {
                    vm.cancel();
                    return vm.load();
                }, function (response) {
                    vm.error = errorMessage(response, 'Could not save the user.');
                });
            };

            vm.edit = function (user) {
                vm.error = '';
                vm.editingId = user.userId;
                // The date input needs a Date object in local time.
                var parts = user.dateOfBirth.substring(0, 10).split('-');
                vm.form = {
                    name: user.name,
                    email: user.email,
                    designation: user.designation,
                    dateOfBirth: new Date(+parts[0], parts[1] - 1, +parts[2])
                };
            };

            vm.cancel = function () {
                vm.editingId = null;
                vm.form = { designation: 'Student' };
            };

            vm.remove = function (user) {
                if (!$window.confirm('Delete ' + user.name + '?')) { return; }
                vm.error = '';
                return userService.remove(user.userId).then(function () {
                    if (vm.editingId === user.userId) { vm.cancel(); }
                    return vm.load();
                }, function (response) {
                    vm.error = errorMessage(response, 'Could not delete the user.');
                });
            };

            vm.load();
        }]);